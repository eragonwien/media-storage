namespace MediaStorage.MobileApp.Components.Services;

using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MediaStorage.Shared;
using MediaStorage.Shared.Features.Uploads.CreateUpload;
using Microsoft.AspNetCore.Components.Forms;

internal interface IUploadService
{
    public Task UploadFileAsync(IBrowserFile file, CancellationToken cancellationToken = default);
}

internal sealed class UploadService : IUploadService
{
    private HttpClient HttpClient { get; }

    public UploadService(IHttpClientFactory httpClientFactory)
    {
        this.HttpClient = httpClientFactory.CreateClient("api");
        this.HttpClient.BaseAddress = new Uri("https://192.168.1.6:7000");
        this.HttpClient.DefaultRequestHeaders.Add("X-API-KEY", "xNS1Wzdc8sxD4ESRp953efkSgMtZyq2IEYitwTFn4ynKAZSe9OwLyEKnDUGTtTrO9Lr1ONflMca1jGlPRKagnfm0EdOrC3MsbVFkOeF6AeokTF83FV0hAEKZLA5IXxzZ");
    }

    public async Task UploadFileAsync(IBrowserFile file, CancellationToken cancellationToken = default)
    {
        using var fileStream = file.OpenReadStream(cancellationToken: cancellationToken);
        using var stream = new MemoryStream();

        await fileStream.CopyToAsync(stream, cancellationToken);

        var fileHash = await stream.ComputeHashAsync(cancellationToken);
        var upload = await this.CreateUploadAsync(file.Name, fileHash, cancellationToken);

        await this.SetUploadContentAsync(upload.Id, file.Name, stream, cancellationToken);
        await this.CompleteUploadAsync(upload.Id, cancellationToken);
    }

    private async Task<CreateUploadResponse> CreateUploadAsync(string name, string hash, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/uploads")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new CreateUploadRequest(name, hash)),
                Encoding.UTF8,
                "application/json"),
        };

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var upload = responseContent.Deserialize<CreateUploadResponse>() ?? throw new InvalidOperationException("Failed to deserialize upload response.");

        return upload;
    }

    private async Task SetUploadContentAsync(int uploadId, string name, MemoryStream stream, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/uploads/{uploadId}/content");
        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(stream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(name.GetContentType());

        content.Add(streamContent, name: "file", fileName: name);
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
