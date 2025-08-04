namespace MediaStorage.MobileApp.Components.Pages.Upload;

using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using MediaStorage.Shared;
using MediaStorage.Shared.Features.Uploads.CreateUpload;
using MediaStorage.Shared.Features.Uploads.GetUploads;
using Microsoft.AspNetCore.Components.Forms;

internal sealed class UploadPageService : IUploadPageService
{
    private HttpClient HttpClient { get; }

    public UploadPageService(IHttpClientFactory httpClientFactory)
    {
        this.HttpClient = httpClientFactory.CreateClient("api");
        this.HttpClient.BaseAddress = new Uri("https://192.168.1.6:7000");
        this.HttpClient.DefaultRequestHeaders.Add("X-API-KEY", "xNS1Wzdc8sxD4ESRp953efkSgMtZyq2IEYitwTFn4ynKAZSe9OwLyEKnDUGTtTrO9Lr1ONflMca1jGlPRKagnfm0EdOrC3MsbVFkOeF6AeokTF83FV0hAEKZLA5IXxzZ");
    }

    public async Task UploadFileAsync(IBrowserFile file, CancellationToken cancellationToken = default)
    {
        var upload = await this.CreateUploadAsync(file.Name, cancellationToken);

        await this.SetUploadContentAsync(upload.Id, file, cancellationToken);
        await this.CompleteUploadAsync(upload.Id, cancellationToken);
    }

    public async Task<List<GetUploadsResponseItem>> GetRecentUploadsAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/uploads?skip=0&limit=10");

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var uploads = responseContent.Deserialize<List<GetUploadsResponseItem>>() ?? throw new InvalidOperationException("Failed to deserialize get uploads response.");

        return uploads;
    }

    public async Task<byte[]> GetThumbnailBytesAsync(Guid uploadGuid, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/mediafileThumbnails/{uploadGuid}");

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        return responseContent;
    }

    public string GetThumbnailUrl(Guid uploadGuid)
    {
        return $"{this.HttpClient.BaseAddress}api/mediafileThumbnails/{uploadGuid}";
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

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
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

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    private async Task CompleteUploadAsync(int uploadId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/uploads/{uploadId}/complete");

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
