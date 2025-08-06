namespace MediaStorage.MobileApp.Common.Clients;

using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

internal sealed class ApiClient
{
    public ApiClient(HttpClient httpClient)
    {
        this.HttpClient = httpClient;
        this.HttpClient.BaseAddress = new Uri("https://192.168.1.6:7000");
        this.HttpClient.DefaultRequestHeaders.Add("X-API-KEY", "xNS1Wzdc8sxD4ESRp953efkSgMtZyq2IEYitwTFn4ynKAZSe9OwLyEKnDUGTtTrO9Lr1ONflMca1jGlPRKagnfm0EdOrC3MsbVFkOeF6AeokTF83FV0hAEKZLA5IXxzZ");
    }

    private HttpClient HttpClient { get; }

    internal Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken = default) => this.HttpClient.SendAsync(request, cancellationToken);
}
