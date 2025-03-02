using Asp.Versioning;
using FluentValidation;
using MediaStorage.Server.Api.Features.Uploads.CompleteUpload;
using MediaStorage.Server.Api.Features.Uploads.GetUpload;
using MediaStorage.Server.Api.Features.Uploads.GetUploads;
using MediaStorage.Server.Api.Features.Uploads.InitializeUpload;
using MediaStorage.Server.Api.Features.Uploads.UploadContent;
using MediaStorage.Server.Api.Workers;
using MediaStorage.Server.Data;

namespace MediaStorage.Server.Api;

public static class Extensions
{
	public static void AddServices(this IServiceCollection services, IConfiguration configuration)
	{
		// Services
		services.AddMediaStorageDbContext(configuration.GetConnectionString("DefaultConnection")!);
		services.AddHostedService<MasterWorker>();

		// Validators
		services.AddScoped<IValidator<InitializeUploadRequest>, InitializeUploadRequestValidator>();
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
		builder.MapUploadContentEndpoint();
	}

	public static string UploadBaseDirectory(this IConfiguration configuration)
		=> configuration.GetValue<string>("UploadBaseDirectory") ?? throw new InvalidOperationException("UploadBaseDirectory is not configured");

	public static string MediaFileBaseDirectory(this IConfiguration configuration)
		=> configuration.GetValue<string>("MediaFileBaseDirectory") ?? throw new InvalidOperationException("MediaFileBaseDirectory is not configured");
}
