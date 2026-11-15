using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MediaStorage.Api.Auth;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data;
using MediaStorage.Api.Imaging;
using MediaStorage.Api.Recovery;
using MediaStorage.Api.Services;
using MediaStorage.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

// Configuration options
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

// Core services
builder.Services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
builder.Services.AddSingleton<IMediaRepository, MediaRepository>();
builder.Services.AddSingleton<IStorageManager, StorageManager>();
builder.Services.AddSingleton<IThumbnailService, ThumbnailService>();
builder.Services.AddSingleton<IUserContext, UserContext>();
builder.Services.AddSingleton<IDisasterRecoveryService, DisasterRecoveryService>();

// Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var googleClientId = builder.Configuration["Google:ClientId"];
    options.Authority = "https://accounts.google.com";
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuers = new[] { "https://accounts.google.com", "accounts.google.com" },
        ValidateAudience = !string.IsNullOrWhiteSpace(googleClientId),
        ValidAudience = googleClientId,
        ValidateLifetime = true,
        NameClaimType = "name"
    };

    // When AllowTestTokens is enabled in Development/Testing, allow unauthenticated token handler to fall through
    if (builder.Configuration.GetValue<bool>("Auth:AllowTestTokens"))
    {
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                // Let test tokens proceed to UserContext handler
                context.NoResult();
                return Task.CompletedTask;
            }
        };
    }
});

builder.Services.AddAuthorization();
builder.Services.AddGrpc();

var app = builder.Build();

// Initialize SQLite database
using (var scope = app.Services.CreateScope())
{
    var dbInit = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await dbInit.InitializeAsync();
}

// Disaster recovery mode: dotnet run -- --rebuild-index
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

app.MapGrpcService<DiscoveryServiceImpl>();
app.MapGrpcService<SyncServiceImpl>();
app.MapGrpcService<MediaServiceImpl>();

app.MapGet("/", () => "MediaStorage Backend API is running.");
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }));

app.Run();

// Make the implicit Program class public so test projects can access it
public partial class Program { }
