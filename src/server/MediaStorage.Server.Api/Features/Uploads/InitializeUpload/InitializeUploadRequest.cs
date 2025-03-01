namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public sealed class InitializeUploadRequest
{
	public required string Path { get; init; }

	public required string Hash { get; init; }
}
