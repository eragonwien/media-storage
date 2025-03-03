using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Enums;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace MediaStorage.Server.Api.Features.Uploads.CleanupUpload;

public sealed class CleanupUploadWorker(
	ILogger<CleanupUploadWorker> logger,
	Channel<CleanupUploadMessage> channel,
	IServiceProvider serviceProvider)
	: BackgroundService
{
	public ILogger<CleanupUploadWorker> Logger { get; } = logger;

	public Channel<CleanupUploadMessage> Channel { get; } = channel;

	public IServiceProvider ServiceProvider { get; } = serviceProvider;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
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

					// Remove the upload from the database.
					db.Uploads.Remove(upload);
					await db.SaveChangesAsync(stoppingToken);

					this.Logger.LogInformation("Upload '{UploadId}' is removed from database.", message.UploadId);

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
					this.Logger.LogError(exception, "An error occurred while cleaning up upload '{UploadId}'.", message.UploadId);
				}
			}
		}
	}
}
