using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Common.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Imaging;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Api.Features.DisasterRecovery;
using MediaStorage.Api.Features.Discovery;
using MediaStorage.Api.Features.Media;
using MediaStorage.Api.Features.Sync;

var builder = WebApplication.CreateBuilder(args);

// Configuration options
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

// EF Core SQLite Database
builder.Services.AddDbContext<MediaStorageDbContext>((sp, options) =>
{
    var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
    var dbPath = Path.GetFullPath(storageOptions.DatabasePath);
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

// Feature Slices Repositories & Services
builder.Services.AddScoped<IDiscoveryRepository, DiscoveryRepository>();
builder.Services.AddScoped<ISyncRepository, SyncRepository>();
builder.Services.AddScoped<IMediaFeedRepository, MediaFeedRepository>();
builder.Services.AddScoped<IDisasterRecoveryService, DisasterRecoveryService>();

// Google JWT Bearer Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var webClientId = builder.Configuration["Google:Web:ClientId"] 
                      ?? builder.Configuration["Google:WebClientId"] 
                      ?? builder.Configuration["Google:ClientId"];
    var androidClientId = builder.Configuration["Google:Android:ClientId"] 
                          ?? builder.Configuration["Google:AndroidClientId"];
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

    if (builder.Configuration.GetValue<bool>("Auth:AllowTestTokens"))
    {
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                context.NoResult();
                return Task.CompletedTask;
            }
        };
    }
});

builder.Services.AddAuthorization();
builder.Services.AddGrpc();

var app = builder.Build();

// Auto-initialize database schema via EF Core
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();
    await dbContext.Database.EnsureCreatedAsync();

    // Enable WAL mode on SQLite connection
    await dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;");
    await dbContext.Database.ExecuteSqlRawAsync("PRAGMA synchronous = NORMAL;");
}

// Disaster recovery CLI mode: dotnet run -- --rebuild-index
if (args.Contains("--rebuild-index", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var recovery = scope.ServiceProvider.GetRequiredService<IDisasterRecoveryService>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Starting disaster recovery index reconstruction from filesystem...");
    var report = await recovery.RebuildDatabaseFromStorageAsync();
    logger.LogInformation(
        "Disaster recovery complete: Users={Users}, FilesScanned={Scanned}, Restored={Restored}, Errors={Errors}",
        report.UsersProcessed, report.FilesScanned, report.FilesRestored, report.Errors);
    return;
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Vertical Slice gRPC Service Endpoints
app.MapGrpcService<DiscoveryGrpcService>();
app.MapGrpcService<SyncGrpcService>();
app.MapGrpcService<MediaGrpcService>();

app.MapGet("/", () => "MediaStorage Backend API is running.");
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }));

app.Run();

public partial class Program { }
