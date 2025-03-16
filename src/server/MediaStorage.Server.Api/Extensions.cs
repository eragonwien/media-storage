using Asp.Versioning;
using FluentValidation;
using MediaStorage.Server.Api.Features.Categories.GetCategories;
using MediaStorage.Server.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Server.Api.Features.MediaFiles.GetMediaFile;
using MediaStorage.Server.Api.Features.MediaFiles.GetMediaFileThumbnail;
using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Api.Features.Uploads.CompleteUpload;
using MediaStorage.Server.Api.Features.Uploads.GetUpload;
using MediaStorage.Server.Api.Features.Uploads.GetUploads;
using MediaStorage.Server.Api.Features.Uploads.InitializeUpload;
using MediaStorage.Server.Api.Features.Uploads.RemoveIdleUploads;
using MediaStorage.Server.Api.Features.Uploads.RemoveUploadDirectory;
using MediaStorage.Server.Api.Features.Uploads.SetUploadContent;
using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Entities;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Channels;

namespace MediaStorage.Server.Api;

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
		services.AddScoped<IValidator<InitializeUploadRequest>, InitializeUploadRequestValidator>();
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

	public static string ToStandardHashString(this string hash) => hash.Replace("-", string.Empty).ToLower();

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
}
