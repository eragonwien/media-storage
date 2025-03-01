using System.ComponentModel.DataAnnotations;

namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public sealed class InitializeUploadRequest
{
	[Required]
	public required string Path { get; init; }

	[Required]
	public required string Hash { get; init; }
}
