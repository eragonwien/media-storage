using System.Security.Claims;
using Velopack;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Common.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Api.Common.Imaging;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Api.Common.System;
using MediaStorage.Api.Common.Updates;
using MediaStorage.Api.Features.Admin;
using MediaStorage.Api.Features.Admin.GetCurrentUser;
using MediaStorage.Api.Features.Admin.GetDashboardStats;
using MediaStorage.Api.Features.Admin.GetMediaById;
using MediaStorage.Api.Features.Admin.GetMediaFeed;
using MediaStorage.Api.Features.Admin.GetUsers;
using MediaStorage.Api.Features.Discovery;
using MediaStorage.Api.Features.Discovery.GetServerInfo;
using MediaStorage.Api.Features.Discovery.Ping;
using MediaStorage.Api.Features.Media;
using MediaStorage.Api.Features.Media.GetMediaDetails;
using MediaStorage.Api.Features.Media.GetMediaDownload;
using MediaStorage.Api.Features.Media.GetThumbnail;
using MediaStorage.Api.Features.Sync;
using MediaStorage.Api.Features.Sync.CheckCandidates;
using MediaStorage.Api.Features.Sync.UploadMedia;
using MediaStorage.Api.Features.Updates;
using MediaStorage.Api.Features.Updates.ApplyUpdate;
using MediaStorage.Api.Features.Updates.CheckForUpdates;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;
using MediaGetMediaFeedQuery = MediaStorage.Api.Features.Media.GetMediaFeed.GetMediaFeedQuery;
using MediaGetMediaFeedHandler = MediaStorage.Api.Features.Media.GetMediaFeed.GetMediaFeedHandler;
using AdminGetMediaFeedQuery = MediaStorage.Api.Features.Admin.GetMediaFeed.GetMediaFeedQuery;
using AdminGetMediaFeedHandler = MediaStorage.Api.Features.Admin.GetMediaFeed.GetMediaFeedHandler;
using AdminMediaItemDto = MediaStorage.Shared.Contracts.Admin.MediaItemDto;

// Velopack startup hook handles --velo-install, --velo-update, --velo-restart, etc.
VelopackApp.Build().Run();

var builder = WebApplication.CreateBuilder(args);

// Parse custom command-line overrides for storage and database paths if provided
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--storage") builder.Configuration["Storage:BasePath"] = args[i + 1];
    if (args[i] == "--db") builder.Configuration["Storage:DatabasePath"] = args[i + 1];
}

// Resolve relative Kestrel certificate path across execution directories if configured
var configuredCertPath = builder.Configuration["Kestrel:Endpoints:Https:Certificate:Path"];
if (!string.IsNullOrEmpty(configuredCertPath) && !Path.IsPathRooted(configuredCertPath))
{
    var candidates = new[]
    {
        Path.Combine(AppContext.BaseDirectory, configuredCertPath),
        Path.Combine(Directory.GetCurrentDirectory(), configuredCertPath),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "..", configuredCertPath)
    };
    foreach (var c in candidates)
    {
        if (File.Exists(c))
        {
            builder.Configuration["Kestrel:Endpoints:Https:Certificate:Path"] = Path.GetFullPath(c);
            break;
        }
    }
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
builder.Services.AddHostedService<StartupUpdateHostedService>();

// Feature Slices Repositories & Services
builder.Services.AddScoped<IDiscoveryRepository, DiscoveryRepository>();
builder.Services.AddScoped<ISyncRepository, SyncRepository>();
builder.Services.AddScoped<IMediaFeedRepository, MediaFeedRepository>();

// CQRS Dispatcher, Handlers & Validators
builder.Services.AddHttpClient();
builder.Services.AddScoped<IDispatcher, Dispatcher>();

// Admin Slices
builder.Services.AddScoped<IQueryHandler<GetDashboardStatsQuery, DashboardStatsDto>, GetDashboardStatsHandler>();
builder.Services.AddScoped<IQueryHandler<GetUsersQuery, List<UserSummaryDto>>, GetUsersHandler>();
builder.Services.AddScoped<IQueryHandler<AdminGetMediaFeedQuery, List<AdminMediaItemDto>>, AdminGetMediaFeedHandler>();
builder.Services.AddScoped<IQueryHandler<GetMediaByIdQuery, AdminMediaItemDto?>, GetMediaByIdHandler>();
builder.Services.AddScoped<IQueryHandler<GetCurrentUserQuery, CurrentUserDto>, GetCurrentUserHandler>();

// Discovery Slices
builder.Services.AddScoped<IQueryHandler<PingQuery, PingResponse>, PingHandler>();
builder.Services.AddScoped<IQueryHandler<GetServerInfoQuery, ServerInfoResponse>, GetServerInfoHandler>();

// Media Slices
builder.Services.AddScoped<IQueryHandler<MediaGetMediaFeedQuery, MediaFeedResponse>, MediaGetMediaFeedHandler>();
builder.Services.AddScoped<IValidator<GetMediaDetailsQuery>, GetMediaDetailsValidator>();
builder.Services.AddScoped<IQueryHandler<GetMediaDetailsQuery, MediaDetailsResponse>, GetMediaDetailsHandler>();
builder.Services.AddScoped<IValidator<GetThumbnailQuery>, GetThumbnailValidator>();
builder.Services.AddScoped<IQueryHandler<GetThumbnailQuery, GetThumbnailResponse?>, GetThumbnailHandler>();
builder.Services.AddScoped<IValidator<GetMediaDownloadQuery>, GetMediaDownloadValidator>();
builder.Services.AddScoped<IQueryHandler<GetMediaDownloadQuery, GetMediaDownloadResponse?>, GetMediaDownloadHandler>();

// Sync Slices
builder.Services.AddScoped<IValidator<CheckCandidatesCommand>, CheckCandidatesValidator>();
builder.Services.AddScoped<ICommandHandler<CheckCandidatesCommand, CheckCandidatesResponse>, CheckCandidatesHandler>();
builder.Services.AddScoped<IValidator<UploadMediaMetadata>, UploadMediaValidator>();
builder.Services.AddScoped<ICommandHandler<UploadMediaCommand, UploadMediaSummary>, UploadMediaHandler>();

// Updates Slices
builder.Services.AddScoped<IQueryHandler<CheckForUpdatesQuery, UpdateCheckResult>, CheckForUpdatesHandler>();
builder.Services.AddScoped<ICommandHandler<ApplyUpdateCommand, ApplyUpdateResponse>, ApplyUpdateHandler>();

// JWT Bearer Authentication (validates Google ID tokens for Web and Android client IDs)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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

builder.Services.AddAuthorization();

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
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Vertical Slice gRPC Service Endpoints
app.MapGrpcService<DiscoveryGrpcService>();
app.MapGrpcService<SyncGrpcService>();
app.MapGrpcService<MediaGrpcService>();
app.MapGrpcReflectionService();

// System & Update Endpoints
app.MapUpdateEndpoints();

// Admin & Media REST Endpoints
app.MapAdminEndpoints();
app.MapMediaEndpoints();

// Health Check Probe Endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }));

app.Run();
return 0;

public partial class Program { }
