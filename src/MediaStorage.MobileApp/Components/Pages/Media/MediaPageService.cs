namespace MediaStorage.MobileApp.Components.Pages.Media;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediaStorage.MobileApp.Common.Clients;
using MediaStorage.Shared;
using MediaStorage.Shared.Features.Uploads.GetMediaFiles;
using MediaStorage.Shared.Features.Uploads.GetUploadsCount;
using Microsoft.Extensions.Caching.Memory;

internal sealed class MediaPageService(ApiClient client, IMemoryCache cache) : IMediaPageService
{
    private ApiClient Client { get; } = client;

    private IMemoryCache Cache { get; } = cache;

    public async Task<List<GetMediaFilesResponseItem>> GetMediaFilesAsync(int skip, int limit, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/mediafiles?skip={skip}&limit={limit}");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var uploads = responseContent.Deserialize<List<GetMediaFilesResponseItem>>() ?? throw new InvalidOperationException("Failed to deserialize get media files response.");

        return uploads;
    }

    public async Task<int> GetTotalUploadCountAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/uploads/count");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var count = responseContent.Deserialize<GetUploadsCountResponse>() ?? throw new InvalidOperationException("Failed to deserialize get uploads count response.");

        return count.CompletedCount;
    }

    public async Task<byte[]> GetThumbnailBytesAsync(int id, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"mediafile:{id}:thumbnail";

        if (this.Cache.TryGetValue<byte[]>(cacheKey, out var cachedBytes) && cachedBytes != null)
        {
            return cachedBytes;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/mediafiles/{id}/thumbnail");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        this.Cache.Set(cacheKey, bytes, TimeSpan.FromMinutes(2));

        return bytes;
    }

    public async Task<byte[]> GetMediaFileBytesAsync(int id, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/mediafiles/{id}");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        return bytes;
    }
}
