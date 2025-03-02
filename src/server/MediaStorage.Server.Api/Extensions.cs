using MediaStorage.Server.Api.Features.Uploads.CompleteUpload;
using MediaStorage.Server.Api.Features.Uploads.GetUpload;
using MediaStorage.Server.Api.Features.Uploads.GetUploads;
using MediaStorage.Server.Api.Features.Uploads.InitializeUpload;
using MediaStorage.Server.Api.Features.Uploads.UploadContent;

namespace MediaStorage.Server.Api;

public static class Extensions
{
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
