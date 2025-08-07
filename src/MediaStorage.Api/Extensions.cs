namespace MediaStorage.Api;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Channels;
using FluentValidation;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Api.Features.MediaFiles.GetMediaFile;
using MediaStorage.Api.Features.MediaFiles.GetMediaFiles;
using MediaStorage.Api.Features.MediaFiles.GetMediaFileThumbnail;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Api.Features.Uploads.CompleteUpload;
using MediaStorage.Api.Features.Uploads.CreateUpload;
using MediaStorage.Api.Features.Uploads.GetUpload;
using MediaStorage.Api.Features.Uploads.GetUploads;
using MediaStorage.Api.Features.Uploads.GetUploadsCount;
using MediaStorage.Api.Features.Uploads.RemoveIdleUploads;
using MediaStorage.Api.Features.Uploads.RemoveUploadDirectory;
using MediaStorage.Api.Features.Uploads.SetUploadContent;
using MediaStorage.ServiceDefaults;
using MediaStorage.Shared.Features.Uploads.CreateUpload;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

public static class Extensions
{
    public static TBuilder AddWebServiceDefaults<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();

        builder.AddDefaultHealthChecks();

        builder.Services.AddServiceDiscovery();

        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            // Turn on resilience by default
            http.AddStandardResilienceHandler();

            // Turn on service discovery by default
            http.AddServiceDiscovery();
        });

        // Channels
        builder.Services.AddSingleton<MasterChannel>();
        builder.Services.AddSingleton(Channel.CreateUnbounded<RemoveUploadDirectoryMessage>());
        builder.Services.AddSingleton(Channel.CreateUnbounded<GenerateMediaThunmbnailMessage>());

        // Database
        builder.Services.AddMediaStorageDbContext(builder.Configuration.GetConnectionString("DefaultConnection")!);

        // Time provider
        builder.Services.AddSingleton(TimeProvider.System);

        // Validators
        builder.Services.AddScoped<IValidator<CreateUploadRequest>, CreateUploadRequestValidator>();
        builder.Services.AddScoped<IValidator<GetUploadsRequest>, GetUploadsRequestValidator>();
        builder.Services.AddScoped<IValidator<GetMediaFilesRequest>, GetMediaFilesRequestValidator>();
        builder.Services.AddScoped<IValidator<IFormFile>, FormFileValidator>();

        // Workers
        builder.Services.AddHostedService<MasterWorker>();
        builder.Services.AddHostedService<RemoveUploadDirectoryWorker>();
        builder.Services.AddHostedService<RemoveIdleUploadsWorker>();
        builder.Services.AddHostedService<GenerateMediaThunmbnailWorker>();

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        // Adding health checks endpoints to applications in non-development environments has security implications.
        // See https://aka.ms/dotnet/aspire/healthchecks for details before enabling these endpoints in non-development environments.
        if (app.Environment.IsDevelopment())
        {
            // All health checks must pass for app to be considered ready to accept traffic after starting
            app.MapHealthChecks("/health");

            // Only health checks tagged with the "live" tag must pass for app to be considered alive
            app.MapHealthChecks("/alive", new HealthCheckOptions
            {
                Predicate = r => r.Tags.Contains("live")
            });
        }

        return app;
    }

    public static void MapUploadsEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapCompleteUploadEndpoint();
        builder.MapGetUploadEndpoint();
        builder.MapGetUploadsEndpoint();
        builder.MapInitializeUploadEndpoint();
        builder.MapSetUploadContentEndpoint();
        builder.MapGetUploadsCountEndpoint();
        builder.MapGetUploadThumbnailEndpoint();
    }

    public static void MapMediaFilesEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapGetMediaFilesEndpoint();
        builder.MapGetMediaFileEndpoint();
        builder.MapGetMediaFileThumbnailEndpoint();
    }

    public static string UploadBaseDirectory(this IConfiguration configuration) => Path.Combine(configuration.BaseDirectory(), "uploads");

    public static string MediaFileBaseDirectory(this IConfiguration configuration) => Path.Combine(configuration.BaseDirectory(), "mediafiles");

    public static string WorkingBaseDirectory(this IConfiguration configuration) => Path.Combine(configuration.BaseDirectory(), "working");

    public static string ThumbnailPath(this IConfiguration configuration, MediaFile mediaFile) => Path.Combine(configuration.BaseDirectory(), "thumbnails", $"{mediaFile.Id}.jpg");

    public static string BaseDirectory(this IConfiguration configuration) => configuration.GetValue<string>("BaseDirectory") ?? throw new InvalidOperationException("BaseDirectory is not configured");

    public static int UploadIdleMinutes(this IConfiguration configuration) => configuration.GetValue("UploadIdleMinutes", 5);

    public static int UploadIdleCheckIntervalMinutes(this IConfiguration configuration) => configuration.GetValue("UploadIdleCheckIntervalMinutes", 5);

    public static string? GetApiKeyName(this IConfiguration configuration, string? value) => configuration.GetValue<string>($"ApiKeys:{value}");

    public static async Task<string> ComputeHashAsync(this Stream stream, CancellationToken cancellationToken = default)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = await sha256.ComputeHashAsync(stream, cancellationToken);
        stream.Seek(0, SeekOrigin.Begin);

        return BitConverter.ToString(hashBytes).ToStandardHashString();
    }

    public static string ToStandardHashString(this string hash) => hash.Replace("-", string.Empty).ToLower(System.Globalization.CultureInfo.InvariantCulture);

    public static string Name(this ClaimsPrincipal user)
    {
        var name = user.FindFirst(ClaimTypes.Name)?.Value;

        if (string.IsNullOrEmpty(name))
        {
            throw new InvalidOperationException("User name not found.");
        }

        return name;
    }

    public static void CreateDirectory(this string path)
    {
        var directoryName = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directoryName))
        {
            Directory.CreateDirectory(directoryName);
        }
    }

    public static async Task CopyFileAsync(this string sourcePath, string destinationPath)
    {
        destinationPath.CreateDirectory();

        // Copy the file.
        using var sourceStream = File.OpenRead(sourcePath);
        using var destinationStream = File.Open(destinationPath, FileMode.Create);

        await sourceStream.CopyToAsync(destinationStream);
    }

    public static string ToUniqueFilePath(this string path)
    {
        var directory = Path.GetDirectoryName(path);
        var fileName = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        var uniquePath = path;
        var counter = 1;

        while (File.Exists(uniquePath))
        {
            uniquePath = Path.Combine(directory ?? string.Empty, $"{fileName}_{counter}{extension}");
            counter++;
        }

        return uniquePath;
    }

    public static async Task CopyToAsync(this string sourcePath, string destinationPath, CancellationToken cancellationToken = default)
    {
        sourcePath.CreateDirectory();
        destinationPath.CreateDirectory();

        using var sourceStream = File.OpenRead(sourcePath);
        using var destinationStream = File.Open(destinationPath, FileMode.Create);

        await sourceStream.CopyToAsync(destinationStream, cancellationToken);
    }

    private static void AddMediaStorageDbContext(this IServiceCollection services, string connectionString)
    {
        services
            .AddDbContext<MediaStorageDbContext>(options =>
            {
                options.UseSqlite(connectionString);
            });
    }

    private static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();
            })
            .WithTracing(tracing =>
            {
                tracing.AddSource(builder.Environment.ApplicationName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();
            });

        builder.AddOpenTelemetryExporters();

        return builder;
    }

    private static TBuilder AddDefaultHealthChecks<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddHealthChecks()
            // Add a default liveness check to ensure app is responsive
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return builder;
    }
}
