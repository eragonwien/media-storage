namespace MediaStorage.MobileApp.Components.Pages.Media;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediaStorage.Shared;
using MediaStorage.Shared.Features.Uploads.GetUploads;
using MediaStorage.Shared.Features.Uploads.GetUploadsCount;

internal sealed class MediaPageService : IMediaPageService
{
    private HttpClient HttpClient { get; }

    public MediaPageService(IHttpClientFactory httpClientFactory)
    {
        this.HttpClient = httpClientFactory.CreateClient("api");
        this.HttpClient.BaseAddress = new Uri("https://192.168.1.6:7000");
        this.HttpClient.DefaultRequestHeaders.Add("X-API-KEY", "xNS1Wzdc8sxD4ESRp953efkSgMtZyq2IEYitwTFn4ynKAZSe9OwLyEKnDUGTtTrO9Lr1ONflMca1jGlPRKagnfm0EdOrC3MsbVFkOeF6AeokTF83FV0hAEKZLA5IXxzZ");
    }

    public async Task<List<GetUploadsResponseItem>> GetUploadsAsync(int skip, int limit, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/uploads?skip={skip}&limit={limit}");

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var uploads = responseContent.Deserialize<List<GetUploadsResponseItem>>() ?? throw new InvalidOperationException("Failed to deserialize get uploads response.");

        return uploads;
    }

    public async Task<int> GetTotalUploadsCountAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/uploads/count");

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var count = responseContent.Deserialize<GetUploadsCountResponse>() ?? throw new InvalidOperationException("Failed to deserialize get uploads count response.");

        return count.CompletedCount;
    }

    public async Task<byte[]> GetThumbnailBytesAsync(Guid uploadGuid, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/mediafileThumbnails/{uploadGuid}");

        using var response = await this.HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        return responseContent;
    }
}
