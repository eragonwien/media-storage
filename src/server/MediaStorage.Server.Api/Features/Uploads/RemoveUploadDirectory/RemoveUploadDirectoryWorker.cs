using MediaStorage.Server.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace MediaStorage.Server.Api.Features.Uploads.CleanupUpload;

public sealed class RemoveUploadDirectoryWorker(
	ILogger<RemoveUploadDirectoryWorker> logger,
	Channel<RemoveUploadDirectoryMessage> channel,
	IServiceProvider serviceProvider,
	IConfiguration configuration)
	: BackgroundService
{
	public ILogger<RemoveUploadDirectoryWorker> Logger { get; } = logger;

	public Channel<RemoveUploadDirectoryMessage> PostUploadCompletionChannel { get; } = channel;

	public IServiceProvider ServiceProvider { get; } = serviceProvider;

	public IConfiguration Configuration { get; } = configuration;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		MasterWorker.DatabaseMigrationEvent.WaitOne();

		while (await this.PostUploadCompletionChannel.Reader.WaitToReadAsync(stoppingToken))
		{
			while (this.PostUploadCompletionChannel.Reader.TryRead(out var message))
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

					await db.Entry(upload).Reference(x => x.MediaFile).LoadAsync(stoppingToken);

					this.RemoveUploadDirectory(message, upload);
				}
				catch (Exception exception)
				{
					this.Logger.LogError(exception, "An error occurred while cleaning up files of upload '{UploadId}'.", message.UploadId);
				}
			}
		}
	}

	private void RemoveUploadDirectory(RemoveUploadDirectoryMessage message, Data.Entities.Upload upload)
	{
		// Remove the upload directory.
		var uploadDirectory = Path.GetDirectoryName(upload.Path);

		if (Directory.Exists(uploadDirectory))
		{
			Directory.Delete(uploadDirectory, true);
		}

		this.Logger.LogInformation("Directory of upload '{UploadId}' at '{UploadDirectory}' is removed.", message.UploadId, uploadDirectory);
	}
}
