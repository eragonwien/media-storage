namespace MediaStorage.Api;
using Asp.Versioning;
using FluentValidation;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.Categories.GetCategories;
using MediaStorage.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Api.Features.MediaFiles.GetMediaFile;
using MediaStorage.Api.Features.MediaFiles.GetMediaFileThumbnail;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Api.Features.Uploads.CompleteUpload;
using MediaStorage.Api.Features.Uploads.CreateUpload;
using MediaStorage.Api.Features.Uploads.GetUpload;
using MediaStorage.Api.Features.Uploads.GetUploads;
using MediaStorage.Api.Features.Uploads.RemoveIdleUploads;
using MediaStorage.Api.Features.Uploads.RemoveUploadDirectory;
using MediaStorage.Api.Features.Uploads.SetUploadContent;
using MediaStorage.Shared.Common.Enums;
using MediaStorage.Shared.Features.Uploads.CreateUpload;
using MediaStorage.Shared.Features.Uploads.GetUploads;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Channels;

public static class Extensions
{
    public static void AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Channels
        services.AddSingleton<MasterChannel>();
        services.AddSingleton(Channel.CreateUnbounded<RemoveUploadDirectoryMessage>());
        services.AddSingleton(Channel.CreateUnbounded<GenerateMediaThunmbnailMessage>());

        // Database
        services.AddMediaStorageDbContext(configuration.GetConnectionString("DefaultConnection")!);

        // Time provider
        services.AddSingleton(TimeProvider.System);

        // Validators
        services.AddScoped<IValidator<CreateUploadRequest>, CreateUploadRequestValidator>();
        services.AddScoped<IValidator<GetUploadsRequest>, GetUploadsRequestValidator>();
        services.AddScoped<IValidator<IFormFile>, FormFileValidator>();

        // Workers
        services.AddHostedService<MasterWorker>();
        services.AddHostedService<RemoveUploadDirectoryWorker>();
        services.AddHostedService<RemoveIdleUploadsWorker>();
        services.AddHostedService<GenerateMediaThunmbnailWorker>();
    }

    public static void AddVersioning(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.ReportApiVersions = true;
            options.AssumeDefaultVersionWhenUnspecified = false;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        });

        services.AddEndpointsApiExplorer();
    }

    public static void MapUploadsEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapCompleteUploadEndpoint();
        builder.MapGetUploadEndpoint();
        builder.MapGetUploadsEndpoint();
        builder.MapInitializeUploadEndpoint();
        builder.SetUploadContentEndpoint();
    }

    public static void MapCategoriesEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapGetCategoriesEndpoint();
    }

    public static void MapMediaFilesEndpoints(this IEndpointRouteBuilder builder)
    {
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

    public static async Task<bool> HasEqualSha256HashAsync(this Stream stream, string hash)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = await sha256.ComputeHashAsync(stream);
        stream.Seek(0, SeekOrigin.Begin);

        var compareHash = BitConverter.ToString(hashBytes).ToStandardHashString();

        return string.Equals(hash, compareHash, StringComparison.Ordinal);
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

    public static CategoryType GetCategoryType(this string path) => Path.GetExtension(path) switch
    {
        // Document Types
        ".doc" => CategoryType.Document,  // Microsoft Word Document
        ".docx" => CategoryType.Document, // Microsoft Word Open XML Document
        ".pdf" => CategoryType.Document, // Portable Document Format
        ".xls" => CategoryType.Document, // Microsoft Excel Spreadsheet
        ".xlsx" => CategoryType.Document, // Microsoft Excel Open XML Spreadsheet
        ".ppt" => CategoryType.Document, // Microsoft PowerPoint Presentation
        ".pptx" => CategoryType.Document, // Microsoft PowerPoint Open XML Presentation
        ".txt" => CategoryType.Document, // Plain Text File
        ".rtf" => CategoryType.Document, // Rich Text Format
        ".xml" => CategoryType.Document, // XML File
        ".csv" => CategoryType.Document, // Comma-Separated Values
        ".odt" => CategoryType.Document, // OpenDocument Text Document
        ".ods" => CategoryType.Document, // OpenDocument Spreadsheet
        ".odp" => CategoryType.Document, // OpenDocument Presentation
        ".pages" => CategoryType.Document, // Apple Pages Document
        ".numbers" => CategoryType.Document, // Apple Numbers Spreadsheet
        ".key" => CategoryType.Document, // Apple Keynote Presentation

        // Image Types
        ".jpg" => CategoryType.Image,    // JPEG Image
        ".jpeg" => CategoryType.Image,   // JPEG Image
        ".png" => CategoryType.Image,    // Portable Network Graphics
        ".gif" => CategoryType.Image,    // Graphics Interchange Format
        ".bmp" => CategoryType.Image,    // Bitmap Image
        ".tiff" => CategoryType.Image,   // Tagged Image File Format
        ".tif" => CategoryType.Image,    // Tagged Image File Format
        ".svg" => CategoryType.Image,    // Scalable Vector Graphics
        ".webp" => CategoryType.Image,   // WebP Image
        ".ico" => CategoryType.Image,    // Icon File
        ".psd" => CategoryType.Image,    // Adobe Photoshop Document
        ".ai" => CategoryType.Image,     // Adobe Illustrator Artwork
        ".eps" => CategoryType.Image,    // Encapsulated PostScript

        // Audio Types
        ".mp3" => CategoryType.Audio,    // MP3 Audio
        ".wav" => CategoryType.Audio,    // Waveform Audio File Format
        ".wma" => CategoryType.Audio,    // Windows Media Audio
        ".m4a" => CategoryType.Audio,    // MPEG-4 Audio
        ".aac" => CategoryType.Audio,    // Advanced Audio Coding
        ".flac" => CategoryType.Audio,   // Free Lossless Audio Codec
        ".ogg" => CategoryType.Audio,   // Ogg Vorbis Audio
        ".aiff" => CategoryType.Audio,  // Audio Interchange File Format
        ".mid" => CategoryType.Audio,   // MIDI File
        ".midi" => CategoryType.Audio,  // MIDI File

        // Video Types
        ".avi" => CategoryType.Video,   // Audio Video Interleave
        ".mp4" => CategoryType.Video,   // MPEG-4 Video
        ".wmv" => CategoryType.Video,   // Windows Media Video
        ".flv" => CategoryType.Video,   // Flash Video
        ".mkv" => CategoryType.Video,   // Matroska Video
        ".mov" => CategoryType.Video,   // Apple QuickTime Movie
        ".mpeg" => CategoryType.Video,  // MPEG Video
        ".mpg" => CategoryType.Video,   // MPEG Video
        ".3gp" => CategoryType.Video,   // 3GPP Multimedia File
        ".webm" => CategoryType.Video,  // WebM Video
        ".vob" => CategoryType.Video,   // DVD Video Object
        ".m4v" => CategoryType.Video,   // iTunes Video File

        // Other Types
        _ => CategoryType.Other,        // Default for unknown file types
    };

    public static string GetContentType(this string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        // Document Types
        ".doc" => "application/msword",  // Microsoft Word Document
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document", // Microsoft Word Open XML Document
        ".pdf" => "application/pdf", // Portable Document Format
        ".xls" => "application/vnd.ms-excel", // Microsoft Excel Spreadsheet
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", // Microsoft Excel Open XML Spreadsheet
        ".ppt" => "application/vnd.ms-powerpoint", // Microsoft PowerPoint Presentation
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation", // Microsoft PowerPoint Open XML Presentation
        ".txt" => "text/plain", // Plain Text File
        ".rtf" => "application/rtf", // Rich Text Format
        ".xml" => "application/xml", // XML File
        ".csv" => "text/csv", // Comma-Separated Values
        ".odt" => "application/vnd.oasis.opendocument.text", // OpenDocument Text Document
        ".ods" => "application/vnd.oasis.opendocument.spreadsheet", // OpenDocument Spreadsheet
        ".odp" => "application/vnd.oasis.opendocument.presentation", // OpenDocument Presentation
        ".pages" => "application/vnd.apple.pages", // Apple Pages Document
        ".numbers" => "application/vnd.apple.numbers", // Apple Numbers Spreadsheet
        ".key" => "application/vnd.apple.keynote", // Apple Keynote Presentation

        // Image Types
        ".jpg" => "image/jpeg",    // JPEG Image
        ".jpeg" => "image/jpeg",   // JPEG Image
        ".png" => "image/png",    // Portable Network Graphics
        ".gif" => "image/gif",    // Graphics Interchange Format
        ".bmp" => "image/bmp",    // Bitmap Image
        ".tiff" => "image/tiff",   // Tagged Image File Format
        ".tif" => "image/tiff",    // Tagged Image File Format
        ".svg" => "image/svg+xml",    // Scalable Vector Graphics
        ".webp" => "image/webp",   // WebP Image
        ".ico" => "image/x-icon",    // Icon File
        ".psd" => "image/vnd.adobe.photoshop",    // Adobe Photoshop Document
        ".ai" => "application/postscript",     // Adobe Illustrator Artwork
        ".eps" => "application/postscript",    // Encapsulated PostScript

        // Audio Types
        ".mp3" => "audio/mpeg",    // MP3 Audio
        ".wav" => "audio/wav",    // Waveform Audio File Format
        ".wma" => "audio/x-ms-wma",    // Windows Media Audio
        ".m4a" => "audio/mp4",    // MPEG-4 Audio
        ".aac" => "audio/aac",    // Advanced Audio Coding
        ".flac" => "audio/flac",   // Free Lossless Audio Codec
        ".ogg" => "audio/ogg",   // Ogg Vorbis Audio
        ".aiff" => "audio/aiff",  // Audio Interchange File Format
        ".mid" => "audio/midi",   // MIDI File
        ".midi" => "audio/midi",  // MIDI File

        // Video Types
        ".avi" => "video/x-msvideo",   // Audio Video Interleave
        ".mp4" => "video/mp4",   // MPEG-4 Video
        ".wmv" => "video/x-ms-wmv",   // Windows Media Video
        ".flv" => "video/x-flv",   // Flash Video
        ".mkv" => "video/x-matroska",   // Matroska Video
        ".mov" => "video/quicktime",   // Apple QuickTime Movie
        ".mpeg" => "video/mpeg",  // MPEG Video
        ".mpg" => "video/mpeg",   // MPEG Video
        ".3gp" => "video/3gpp",   // 3GPP Multimedia File
        ".webm" => "video/webm",  // WebM Video
        ".vob" => "video/dvd",   // DVD Video Object
        ".m4v" => "video/x-m4v",   // iTunes Video File

        // Other Types
        _ => "application/octet-stream",        // Default for unknown file types
    };

    private static void AddMediaStorageDbContext(this IServiceCollection services, string connectionString)
    {
        services
            .AddDbContext<MediaStorageDbContext>(options =>
            {
                options.UseSqlite(connectionString);
                options.UseSeeding(SeedData);
                options.UseAsyncSeeding(SeedDataAsync);
            });
    }

    private static void SeedData(
        DbContext context,
        bool arg2)
    {
        SeedCategory(context, CategoryType.Document);
        SeedCategory(context, CategoryType.Image);
        SeedCategory(context, CategoryType.Audio);
        SeedCategory(context, CategoryType.Video);
        SeedCategory(context, CategoryType.Other);
        SeedCategory(context, CategoryType.Unoccupied);
    }

    private static async Task SeedDataAsync(DbContext context, bool arg2, CancellationToken cancellationToken = default)
    {
        await SeedCategoryAsync(context, CategoryType.Document, cancellationToken);
        await SeedCategoryAsync(context, CategoryType.Image, cancellationToken);
        await SeedCategoryAsync(context, CategoryType.Audio, cancellationToken);
        await SeedCategoryAsync(context, CategoryType.Video, cancellationToken);
        await SeedCategoryAsync(context, CategoryType.Other, cancellationToken);
        await SeedCategoryAsync(context, CategoryType.Unoccupied, cancellationToken);
    }

    private static void SeedCategory(DbContext context, CategoryType type)
    {
        var category = context.Set<Category>().SingleOrDefault(x => x.Type == type);

        if (category == null)
        {
            category = new Category
            {
                Type = type,
                Created = DateTime.UtcNow,
            };

            context.Set<Category>().Add(category);
        }

        context.SaveChanges();
    }

    private static async Task SeedCategoryAsync(DbContext context, CategoryType type, CancellationToken cancellationToken = default)
    {
        var category = await context.Set<Category>().SingleOrDefaultAsync(x => x.Type == type, cancellationToken);

        if (category == null)
        {
            category = new Category
            {
                Type = type,
                Created = DateTime.UtcNow,
            };

            context.Set<Category>().Add(category);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
