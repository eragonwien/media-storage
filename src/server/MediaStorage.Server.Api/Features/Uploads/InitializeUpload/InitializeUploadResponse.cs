using MediaStorage.Server.Data.Enums;

namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public sealed class InitializeUploadResponse
{
	public required int Id { get; init; }

	public required string Name { get; init; }

	public required double Size { get; init; }

	public required CategoryType CategoryType { get; init; }

	public required UploadState State { get; init; }
}
