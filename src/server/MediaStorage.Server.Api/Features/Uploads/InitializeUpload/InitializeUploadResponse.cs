using MediaStorage.Server.Data.Enums;

namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public sealed class InitializeUploadResponse
{
	public required int Id { get; init; }

	public required Guid Guid { get; init; }

	public required string Name { get; init; }

	public required double Size { get; init; }

	public required UploadState State { get; init; }

	public required InitializeUploadResponseCategory Category { get; init; }

	public sealed class InitializeUploadResponseCategory
	{
		public required int Id { get; init; }

		public required string Name { get; init; }

		public required CategoryType Type { get; init; }
	}
}
