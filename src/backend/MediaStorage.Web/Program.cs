using System.Net.Security;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Web.Components;
using MediaStorage.Web.Features.Admin;
using MediaStorage.Web.Infrastructure;
using MudBlazor.Services;
using Velopack;

VelopackApp.Build().Run();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

// Configure HttpClient for MediaStorage.Api (trusts shared CA certificate if present)
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7211";
var caCertPath = builder.Configuration["Api:CaCertificatePath"];
var resolvedCaCert = ResolveCertificatePath(caCertPath);

builder.Services.AddHttpClient(MediaStorageApiClient.HttpClientName, client =>
{
    client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
})
.ConfigurePrimaryHttpMessageHandler(() =>
{
    var handler = new HttpClientHandler();
    if (resolvedCaCert != null)
    {
        handler.ServerCertificateCustomValidationCallback = (_, cert, _, sslPolicyErrors) =>
        {
            if (sslPolicyErrors == SslPolicyErrors.None) return true;
            if (cert == null) return false;
            if ((sslPolicyErrors & ~SslPolicyErrors.RemoteCertificateChainErrors) != 0) return false;

            using var chain = new X509Chain();
            chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.CustomTrustStore.Add(resolvedCaCert);
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.IgnoreWrongUsage;
            using var cert2 = new X509Certificate2(cert);
            return chain.Build(cert2);
        };
    }
    return handler;
});

builder.Services.AddScoped<IMediaStorageApiClient, MediaStorageApiClient>();

// CQRS Dispatcher & Query Handlers
builder.Services.AddScoped<IDispatcher, Dispatcher>();
builder.Services.AddScoped<IQueryHandler<GetDashboardStatsQuery, DashboardStatsDto>, GetDashboardStatsQueryHandler>();
builder.Services.AddScoped<IQueryHandler<GetUsersQuery, List<UserSummaryDto>>, GetUsersQueryHandler>();
builder.Services.AddScoped<IQueryHandler<GetMediaFeedQuery, List<MediaItemDto>>, GetMediaFeedQueryHandler>();
builder.Services.AddScoped<IQueryHandler<GetCurrentUserQuery, CurrentUserDto>, GetCurrentUserQueryHandler>();

// Cookie + Google OAuth Authentication (runs on localhost; forwards Google id_token to MediaStorage.Api)
var authBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/login";
    options.LogoutPath = "/logout";
    options.AccessDeniedPath = "/access-denied";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;
});

var googleClientId = builder.Configuration["Google:Web:ClientId"];
var googleClientSecret = builder.Configuration["Google:Web:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authBuilder.AddGoogle(GoogleDefaults.AuthenticationScheme, options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.Scope.Add("email");
        options.Scope.Add("profile");
        options.SaveTokens = true;
        options.Events.OnCreatingTicket = ctx =>
        {
            string? idToken = null;
            if (ctx.TokenResponse?.Response?.RootElement.TryGetProperty("id_token", out var tokenProp) == true)
            {
                idToken = tokenProp.GetString();
            }

            if (!string.IsNullOrWhiteSpace(idToken))
            {
                ctx.Identity?.AddClaim(new Claim(MediaStorageApiClient.IdTokenClaimType, idToken));
            }

            return Task.CompletedTask;
        };
    });
}

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Web Auth Endpoints
app.MapGet("/login-google", () =>
{
    return Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, [GoogleDefaults.AuthenticationScheme]);
});

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

// Authenticated Media Proxy Endpoints -> forwards requests with Bearer id_token to MediaStorage.Api
app.MapGet("/media/download/{id}", (string id, HttpContext ctx, IMediaStorageApiClient apiClient, CancellationToken ct) =>
    apiClient.ProxyMediaAsync(ctx, $"/media/download/{Uri.EscapeDataString(id)}", ct))
    .RequireAuthorization();

app.MapGet("/media/stream/{id}", (string id, HttpContext ctx, IMediaStorageApiClient apiClient, CancellationToken ct) =>
    apiClient.ProxyMediaAsync(ctx, $"/media/stream/{Uri.EscapeDataString(id)}", ct))
    .RequireAuthorization();

app.MapGet("/media/thumbnail/{id}", (string id, int? size, HttpContext ctx, IMediaStorageApiClient apiClient, CancellationToken ct) =>
    apiClient.ProxyMediaAsync(ctx, $"/media/thumbnail/{Uri.EscapeDataString(id)}?size={size ?? 256}", ct))
    .RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static X509Certificate2? ResolveCertificatePath(string? configuredPath)
{
    if (string.IsNullOrWhiteSpace(configuredPath)) return null;

    var candidates = Path.IsPathRooted(configuredPath)
        ? new[] { configuredPath }
        : new[]
        {
            Path.Combine(AppContext.BaseDirectory, configuredPath),
            Path.Combine(Directory.GetCurrentDirectory(), configuredPath),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "..", configuredPath)
        };

    foreach (var candidate in candidates)
    {
        if (File.Exists(candidate))
        {
            return X509CertificateLoader.LoadCertificateFromFile(candidate);
        }
    }

    return null;
}
