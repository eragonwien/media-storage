using MediaStorage.Server.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Server.Api.Features.Uploads.CleanupUpload;
using System.Threading.Channels;

namespace MediaStorage.Server.Api.Features.Shared;

public sealed class MasterChannel(
	Channel<RemoveUploadDirectoryMessage> removeUploadDirectoryChannel, 
	Channel<GenerateMediaThunmbnailMessage> generateMediaThunmbnailChannel)
{
	public Channel<RemoveUploadDirectoryMessage> RemoveUploadDirectoryChannel { get; } = removeUploadDirectoryChannel;

	public Channel<GenerateMediaThunmbnailMessage> GenerateMediaThunmbnailChannel { get; } = generateMediaThunmbnailChannel;
}
