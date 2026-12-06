using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;

namespace MediaStorage.Web.Infrastructure;

public interface IMediaStorageApiClient
{
    Task<T?> GetFromJsonAsync<T>(string relativeUrl, CancellationToken ct = default);
    Task ProxyMediaAsync(HttpContext httpContext, string relativeUrl, CancellationToken ct = default);
}

public sealed class MediaStorageApiClient(
    IHttpClientFactory httpClientFactory,
    IHttpContextAccessor httpContextAccessor,
    AuthenticationStateProvider authenticationStateProvider) : IMediaStorageApiClient
{
    public const string HttpClientName = "MediaStorageApi";
    public const string IdTokenClaimType = "id_token";

    public async Task<T?> GetFromJsonAsync<T>(string relativeUrl, CancellationToken ct = default)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, relativeUrl);
        using var response = await client.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
    }

    public async Task ProxyMediaAsync(HttpContext httpContext, string relativeUrl, CancellationToken ct = default)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, relativeUrl);

        if (httpContext.Request.Headers.TryGetValue("Range", out var rangeHeader))
        {
            request.Headers.TryAddWithoutValidation("Range", (IEnumerable<string>)rangeHeader);
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        httpContext.Response.StatusCode = (int)response.StatusCode;

        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.PartialContent)
        {
            return;
        }

        if (response.Content.Headers.ContentType is { } contentType)
        {
            httpContext.Response.ContentType = contentType.ToString();
        }
        if (response.Content.Headers.ContentLength.HasValue)
        {
            httpContext.Response.ContentLength = response.Content.Headers.ContentLength.Value;
        }
        if (response.Content.Headers.ContentDisposition is { } contentDisposition)
        {
            httpContext.Response.Headers.ContentDisposition = contentDisposition.ToString();
        }
        if (response.Headers.TryGetValues("Accept-Ranges", out var acceptRanges))
        {
            httpContext.Response.Headers["Accept-Ranges"] = acceptRanges.ToArray();
        }
        if (response.Content.Headers.ContentRange is { } contentRange)
        {
            httpContext.Response.Headers["Content-Range"] = contentRange.ToString();
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        await stream.CopyToAsync(httpContext.Response.Body, ct);
    }

    private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(HttpMethod method, string relativeUrl)
    {
        var request = new HttpRequestMessage(method, relativeUrl);
        var idToken = await ResolveIdTokenAsync();
        if (!string.IsNullOrWhiteSpace(idToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", idToken);
        }
        return request;
    }

    private async Task<string?> ResolveIdTokenAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext != null)
        {
            var claimToken = httpContext.User.FindFirstValue(IdTokenClaimType);
            if (!string.IsNullOrWhiteSpace(claimToken))
            {
                return claimToken;
            }

            var authToken = await httpContext.GetTokenAsync("id_token");
            if (!string.IsNullOrWhiteSpace(authToken))
            {
                return authToken;
            }
        }

        try
        {
            var authState = await authenticationStateProvider.GetAuthenticationStateAsync();
            return authState.User.FindFirstValue(IdTokenClaimType);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
