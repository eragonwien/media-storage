namespace MediaStorage.MobileApp.Components.Services;

using System.Net.Http;
using Microsoft.AspNetCore.Components.Forms;

internal interface IUploadService
{
    public Task UploadFileAsync(IBrowserFile file);
}

internal sealed class UploadService : IUploadService
{
    private HttpClient HttpClient { get; }

    public UploadService(IHttpClientFactory httpClientFactory)
    {
        this.HttpClient = httpClientFactory.CreateClient();
        this.HttpClient.BaseAddress = new Uri("https://192.168.1.6:7000");
        this.HttpClient.DefaultRequestHeaders.Add("X-API-KEY", "xNS1Wzdc8sxD4ESRp953efkSgMtZyq2IEYitwTFn4ynKAZSe9OwLyEKnDUGTtTrO9Lr1ONflMca1jGlPRKagnfm0EdOrC3MsbVFkOeF6AeokTF83FV0hAEKZLA5IXxzZ");
    }

    public async Task UploadFileAsync(IBrowserFile file)
    {
    }

    private async Task CreateUploadAsync(IBrowserFile file)
    {
        throw new NotImplementedException();
    }
}
