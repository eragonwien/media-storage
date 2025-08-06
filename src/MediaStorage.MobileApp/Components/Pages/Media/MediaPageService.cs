namespace MediaStorage.MobileApp.Components.Pages.Media;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediaStorage.MobileApp.Common.Clients;
using MediaStorage.Shared;
using MediaStorage.Shared.Features.Uploads.GetUploads;
using MediaStorage.Shared.Features.Uploads.GetUploadsCount;

internal sealed class MediaPageService(ApiClient client) : IMediaPageService
{
    private ApiClient Client { get; } = client;

    public async Task<List<GetUploadsResponseItem>> GetUploadsAsync(int skip, int limit, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/uploads?skip={skip}&limit={limit}");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var uploads = responseContent.Deserialize<List<GetUploadsResponseItem>>() ?? throw new InvalidOperationException("Failed to deserialize get uploads response.");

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
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/mediafiles/{id}/thumbnail");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        return responseContent;
    }
}
