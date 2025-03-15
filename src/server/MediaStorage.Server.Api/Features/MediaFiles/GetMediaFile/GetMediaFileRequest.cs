using MediaStorage.Server.Api.Features.Shared;

namespace MediaStorage.Server.Api.Features.MediaFiles.GetMediaFile;

public sealed class GetMediaFileRequest
{
	public MediaFileQuality? Quality { get; set; }
}
