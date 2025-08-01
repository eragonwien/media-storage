namespace MediaStorage.Api.Features.Shared;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Api.Features.Uploads.RemoveUploadDirectory;
using System.Threading.Channels;

public sealed class MasterChannel(
    Channel<RemoveUploadDirectoryMessage> removeUploadDirectoryChannel,
    Channel<GenerateMediaThunmbnailMessage> generateMediaThunmbnailChannel)
{
    private Channel<RemoveUploadDirectoryMessage> RemoveUploadDirectoryChannel { get; } = removeUploadDirectoryChannel;

    private Channel<GenerateMediaThunmbnailMessage> GenerateMediaThunmbnailChannel { get; } = generateMediaThunmbnailChannel;

    internal async Task ScheduleUploadDirectoryRemovalAsync(Upload upload, CancellationToken cancellationToken = default)
        => await this.RemoveUploadDirectoryChannel.Writer.WriteAsync(new RemoveUploadDirectoryMessage(upload.Id), cancellationToken);

    internal async Task ScheduleGenerateMediaThunmbnailAsync(MediaFile mediaFile, CancellationToken cancellationToken = default)
        => await this.GenerateMediaThunmbnailChannel.Writer.WriteAsync(new GenerateMediaThunmbnailMessage(mediaFile.Id), cancellationToken);
}
