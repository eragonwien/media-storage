namespace MediaStorage.MobileApp.Components.Pages.Upload;

using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using MediaStorage.MobileApp.Common.Clients;
using MediaStorage.Shared;
using MediaStorage.Shared.Features.Uploads.CreateUpload;
using MediaStorage.Shared.Features.Uploads.GetUploads;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Caching.Memory;

internal sealed class UploadPageService(ApiClient client, IMemoryCache cache) : IUploadPageService
{
    private ApiClient Client { get; } = client;

    private IMemoryCache Cache { get; } = cache;

    public async Task UploadFileAsync(IBrowserFile file, CancellationToken cancellationToken = default)
    {
        var upload = await this.CreateUploadAsync(file.Name, cancellationToken);

        await this.SetUploadContentAsync(upload.Id, file, cancellationToken);
        await this.CompleteUploadAsync(upload.Id, cancellationToken);
    }

    public async Task<List<GetUploadsResponseItem>> GetRecentUploadsAsync(int limit, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/uploads?limit={limit}");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var uploads = responseContent.Deserialize<List<GetUploadsResponseItem>>() ?? throw new InvalidOperationException("Failed to deserialize get uploads response.");

        return uploads;
    }

    public async Task<byte[]> GetThumbnailBytesAsync(int id, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"upload:{id}:thumbnail";

        if (this.Cache.TryGetValue<byte[]>(cacheKey, out var cachedBytes) && cachedBytes != null)
        {
            return cachedBytes;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/uploads/{id}/thumbnail");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        this.Cache.Set(cacheKey, bytes, TimeSpan.FromMinutes(2));

        return bytes;
    }

    private async Task<CreateUploadResponse> CreateUploadAsync(string name, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/uploads")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new CreateUploadRequest(name)),
                Encoding.UTF8,
                "application/json"),
        };

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var upload = responseContent.Deserialize<CreateUploadResponse>() ?? throw new InvalidOperationException("Failed to deserialize upload response.");

        return upload;
    }

    private async Task SetUploadContentAsync(int uploadId, IBrowserFile file, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/uploads/{uploadId}/content");
        using var stream = file.OpenReadStream(Constants.MaxAllowedStreamSize, cancellationToken: cancellationToken);
        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(stream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.Name.GetContentType());

        content.Add(streamContent, name: "file", fileName: file.Name);
        request.Content = content;

        using var response = await this.Client.SendAsync(request, cancellationToken);

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    private async Task CompleteUploadAsync(int uploadId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/uploads/{uploadId}/complete");

        using var response = await this.Client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
