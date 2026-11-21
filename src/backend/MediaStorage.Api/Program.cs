using System.Security.Claims;
using Velopack;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Common.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Imaging;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Api.Common.System;
using MediaStorage.Api.Components;
using MediaStorage.Api.Features.Admin;
using MediaStorage.Api.Features.Discovery;
using MediaStorage.Api.Features.Media;
using MediaStorage.Api.Features.Sync;
using MediaStorage.Api.Features.Updates;

// Velopack startup hook handles --velo-install, --velo-update, --velo-restart, etc.
VelopackApp.Build().Run();

var builder = WebApplication.CreateBuilder(args);

// Parse custom command-line overrides for storage and database paths if provided
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--storage") builder.Configuration["Storage:BasePath"] = args[i + 1];
    if (args[i] == "--db") builder.Configuration["Storage:DatabasePath"] = args[i + 1];
}

// Early check: CLI Service & Process Management (install, uninstall, start, stop, status, autostart, help)
var cliExitCode = await CliServiceManager.TryHandleCommandAsync(args, builder.Configuration);
if (cliExitCode.HasValue)
{
    return cliExitCode.Value;
}

// Configuration options
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

// EF Core SQLite Database
builder.Services.AddDbContext<MediaStorageDbContext>((sp, options) =>
{
    var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
    var dbPath = storageOptions.GetResolvedDatabasePath();
    var dbDir = Path.GetDirectoryName(dbPath);
    if (!string.IsNullOrEmpty(dbDir) && !Directory.Exists(dbDir))
    {
        Directory.CreateDirectory(dbDir);
    }
    options.UseSqlite($"Data Source={dbPath}");
});

// Common Infrastructure Services
builder.Services.AddSingleton<IStorageManager, StorageManager>();
builder.Services.AddSingleton<IThumbnailService, ThumbnailService>();
builder.Services.AddSingleton<IUserContext, UserContext>();
builder.Services.AddSingleton<IVelopackUpdateService, VelopackUpdateService>();

// Feature Slices Repositories & Services
builder.Services.AddScoped<IDiscoveryRepository, DiscoveryRepository>();
builder.Services.AddScoped<ISyncRepository, SyncRepository>();
builder.Services.AddScoped<IMediaFeedRepository, MediaFeedRepository>();

// Web & Storage Integrity Services
builder.Services.AddHttpClient();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<StorageConsistencyService>();
builder.Services.AddScoped<IStorageConsistencyService>(sp => sp.GetRequiredService<StorageConsistencyService>());
builder.Services.AddScoped<IStorageRebuilder>(sp => sp.GetRequiredService<StorageConsistencyService>());

// Dual Authentication Configuration:
// - "SmartScheme" inspects the Authorization header: routes "Bearer ..." to JwtBearer, else Cookie
var authBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "SmartScheme";
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddPolicyScheme("SmartScheme", "Bearer or Cookie", options =>
{
    options.ForwardDefaultSelector = context =>
    {
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return JwtBearerDefaults.AuthenticationScheme;
        }
        return CookieAuthenticationDefaults.AuthenticationScheme;
    };
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/login";
    options.LogoutPath = "/logout";
    options.AccessDeniedPath = "/access-denied";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;
})
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    var webClientId = builder.Configuration["Google:Web:ClientId"];
    var androidClientId = builder.Configuration["Google:Android:ClientId"];
    var audiences = new List<string>();
    if (!string.IsNullOrWhiteSpace(webClientId)) audiences.Add(webClientId);
    if (!string.IsNullOrWhiteSpace(androidClientId) && !audiences.Contains(androidClientId)) audiences.Add(androidClientId);

    options.Authority = "https://accounts.google.com";
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuers = new[] { "https://accounts.google.com", "accounts.google.com" },
        ValidateAudience = audiences.Count > 0,
        ValidAudiences = audiences.Count > 0 ? audiences : null,
        ValidateLifetime = true,
        NameClaimType = "name"
    };
});

// Configure Google OAuth for browser web access if client secret is provided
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
    });
}

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Blazor Server Interactive Components
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// gRPC Services & Reflection
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

var app = builder.Build();

// Auto-initialize database schema via EF Core
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();
    await dbContext.Database.EnsureCreatedAsync();

    // Enable WAL mode on SQLite connection
    await dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;");
    await dbContext.Database.ExecuteSqlRawAsync("PRAGMA synchronous = NORMAL;");

    var storageOptions = scope.ServiceProvider.GetRequiredService<IOptions<StorageOptions>>().Value;
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Database Path: {DatabasePath}", storageOptions.GetResolvedDatabasePath());
    logger.LogInformation("Media Storage Path: {StoragePath}", storageOptions.GetResolvedBasePath());

    // Check for CLI Disaster Recovery --rebuild-index mode
    if (args.Contains("--rebuild-index") || args.Contains("rebuild-index"))
    {
        string? customStorage = null;
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--storage") customStorage = args[i + 1];
        }

        logger.LogInformation("Executing Disaster Recovery re-indexing from storage hierarchy...");
        var rebuilder = scope.ServiceProvider.GetRequiredService<IStorageRebuilder>();
        var progress = new Progress<string>(msg => logger.LogInformation("{RebuildProgress}", msg));
        var restored = await rebuilder.RebuildAsync(customStorage, progress);
        logger.LogInformation("Re-indexing completed. Restored records: {RestoredCount}", restored);
        return 0;
    }
}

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

// Vertical Slice gRPC Service Endpoints
app.MapGrpcService<DiscoveryGrpcService>();
app.MapGrpcService<SyncGrpcService>();
app.MapGrpcService<MediaGrpcService>();
app.MapGrpcReflectionService();

// System & Update Endpoints
app.MapUpdateEndpoints();

// Health Check Probe Endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }));

// Web Auth Endpoints
app.MapGet("/login-google", () =>
{
    return Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, [GoogleDefaults.AuthenticationScheme]);
});

app.MapPost("/api/auth/dev-login", async (HttpContext ctx, DevLoginRequest req) =>
{
    var email = string.IsNullOrWhiteSpace(req.Email) ? "admin@mediastorage.local" : req.Email.Trim();
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, email),
        new(ClaimTypes.Email, email),
        new(ClaimTypes.Name, email.Split('@')[0]),
        new("sub", email)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    return Results.Ok(new { success = true, email });
});

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

// Media Stream & Download Endpoints
app.MapGet("/media/download/{id}", async (string id, MediaStorageDbContext db, IStorageManager storage) =>
{
    var media = await db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
    if (media == null) return Results.NotFound("Media not found");

    var absPath = storage.GetAbsolutePath(media.RelativeStoragePath);
    if (!File.Exists(absPath)) return Results.NotFound("File on disk not found");

    return Results.File(absPath, media.MimeType, media.FileName, enableRangeProcessing: true);
});

app.MapGet("/media/stream/{id}", async (string id, MediaStorageDbContext db, IStorageManager storage) =>
{
    var media = await db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
    if (media == null) return Results.NotFound("Media not found");

    var absPath = storage.GetAbsolutePath(media.RelativeStoragePath);
    if (!File.Exists(absPath)) return Results.NotFound("File on disk not found");

    return Results.File(absPath, media.MimeType, enableRangeProcessing: true);
});

app.MapGet("/media/thumbnail/{id}", async (
    string id,
    int? size,
    MediaStorageDbContext db,
    IStorageManager storage,
    IThumbnailService thumbnailService) =>
{
    var targetSize = Math.Clamp(size ?? 256, 64, 1024);
    var media = await db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
    if (media == null) return Results.NotFound();

    var expectedThumbPath = storage.ResolveUserThumbnailPath(media.UserEmail, targetSize, media.ContentHash);
    if (File.Exists(expectedThumbPath))
    {
        return Results.File(expectedThumbPath, "image/webp");
    }

    var originalAbsPath = storage.GetAbsolutePath(media.RelativeStoragePath);
    if (!File.Exists(originalAbsPath)) return Results.NotFound();

    if (media.MimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
    {
        var result = await thumbnailService.GenerateThumbnailAsync(originalAbsPath, expectedThumbPath, media.MimeType, targetSize);
        if (result != null && File.Exists(result.ThumbnailPath))
        {
            return Results.File(result.ThumbnailPath, "image/webp");
        }
    }

    return Results.File(originalAbsPath, media.MimeType);
});

// Map Interactive Blazor Components
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
return 0;

public record DevLoginRequest(string? Email);

public partial class Program { }
