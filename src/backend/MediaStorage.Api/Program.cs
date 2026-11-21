using Velopack;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Common.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Imaging;
using MediaStorage.Api.Common.Storage;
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
builder.Services.AddScoped<IStorageRebuilder, StorageRebuilder>();
builder.Services.AddSingleton<IVelopackUpdateService, VelopackUpdateService>();

// Feature Slices Repositories & Services
builder.Services.AddScoped<IDiscoveryRepository, DiscoveryRepository>();
builder.Services.AddScoped<ISyncRepository, SyncRepository>();
builder.Services.AddScoped<IMediaFeedRepository, MediaFeedRepository>();

// Google JWT Bearer Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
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
    if (args.Contains("--rebuild-index"))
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
        return;
    }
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

app.MapGet("/", () => "MediaStorage Backend API is running.");
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }));

app.Run();

public partial class Program { }
