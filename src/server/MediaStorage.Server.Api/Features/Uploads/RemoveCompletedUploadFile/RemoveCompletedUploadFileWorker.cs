using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace MediaStorage.Server.Api.Features.Uploads.CleanupUpload;

public sealed class RemoveCompletedUploadFileWorker(
	ILogger<RemoveCompletedUploadFileWorker> logger,
	Channel<RemoveCompletedUploadFileMessage> channel,
	IServiceProvider serviceProvider)
	: BackgroundService
{
	public ILogger<RemoveCompletedUploadFileWorker> Logger { get; } = logger;

	public Channel<RemoveCompletedUploadFileMessage> Channel { get; } = channel;

	public IServiceProvider ServiceProvider { get; } = serviceProvider;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		MasterWorker.DatabaseMigrationEvent.WaitOne();

		while (await this.Channel.Reader.WaitToReadAsync(stoppingToken))
		{
			while (this.Channel.Reader.TryRead(out var message))
			{
				try
				{
					using var scope = this.ServiceProvider.CreateScope();
					var db = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();

					var upload = await db.Uploads.SingleOrDefaultAsync(x => x.Id == message.UploadId, stoppingToken);

					if (upload == null)
					{
						this.Logger.LogWarning("Upload '{UploadId}' not found.", message.UploadId);
						continue;
					}

					if (!upload.IsCompleted)
					{
						this.Logger.LogWarning("Upload '{UploadId}' has state '{State}' which is not eligible for this cleanup.", upload.Id, upload.State);
						continue;
					}

					// Remove the upload directory.
					var uploadDirectory = Path.GetDirectoryName(upload.Path);

					if (Directory.Exists(uploadDirectory))
					{
						Directory.Delete(uploadDirectory, true);
					}

					this.Logger.LogInformation("Directory of upload '{UploadId}' at '{UploadDirectory}' is removed.", message.UploadId, uploadDirectory);
				}
				catch (Exception exception)
				{
					this.Logger.LogError(exception, "An error occurred while cleaning up files of upload '{UploadId}'.", message.UploadId);
				}
			}
		}
	}
}
