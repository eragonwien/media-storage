namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public sealed class InitializeUploadRequest
{
	public string? Path { get; set; }

	public string? Hash { get; set; }
}
