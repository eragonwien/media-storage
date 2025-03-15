using Google.Protobuf;
using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using System.Threading.Channels;

namespace MediaStorage.Server.Api.Features.MediaFiles.GenerateMediaThunmbnail;

public sealed class GenerateMediaThunmbnailWorker(
	ILogger<GenerateMediaThunmbnailWorker> logger,
	Channel<GenerateMediaThunmbnailMessage> channel,
	IServiceProvider serviceProvider,
	IConfiguration configuration) 
	: BackgroundService
{
	private ILogger<GenerateMediaThunmbnailWorker> Logger { get; } = logger;

	private Channel<GenerateMediaThunmbnailMessage> Channel { get; } = channel;

	private IServiceProvider ServiceProvider { get; } = serviceProvider;

	private IConfiguration Configuration { get; } = configuration;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		MasterWorker.DatabaseMigrationEvent.WaitOne();

		while (await this.Channel.Reader.WaitToReadAsync(stoppingToken))
		{
			while (this.Channel.Reader.TryRead(out var message))
			{
				await this.GenerateMediaThumbnailAsync(message, stoppingToken);
			}
		}
	}

	private async Task GenerateMediaThumbnailAsync(GenerateMediaThunmbnailMessage message, CancellationToken cancellationToken = default)
	{
		try
		{
			using var scope = this.ServiceProvider.CreateScope();
			var db = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();

			var mediaFile = await db.MediaFiles.SingleOrDefaultAsync(x => x.Id == message.MediaFileId, cancellationToken);

			if (mediaFile == null)
			{
				this.Logger.LogWarning("Media file '{MediaFileId}' not found.", message.MediaFileId);
				return;
			}

			var thumbnailPath = this.Configuration.ThumbnailPath(mediaFile);

			if (File.Exists(thumbnailPath))
			{
				this.Logger.LogInformation("Thumbnail for media file '{MediaFileId}' already exists at '{ThumbnailPath}'.", mediaFile.Id, thumbnailPath);
				return;
			}

			await db.Entry(mediaFile).Reference(x => x.Category).LoadAsync(cancellationToken);

			switch (mediaFile.Category!.Type)
			{
				case Data.Enums.CategoryType.Document:
					await this.GenerateDocumentThumbnailAsync(mediaFile, thumbnailPath, cancellationToken);
					break;
				case Data.Enums.CategoryType.Image:
					await this.GenerateImageThumbnailAsync(mediaFile, thumbnailPath, cancellationToken);
					break;
				case Data.Enums.CategoryType.Video:
					await this.GenerateVideoThumbnailAsync(mediaFile, thumbnailPath, cancellationToken);
					break;
				default:
					break;
			}

			this.Logger.LogInformation("Thumbnail of '{MediaFileId}' is generated at '{ThumbnailPath}' is removed.", message.MediaFileId, thumbnailPath);
		}
		catch (Exception exception)
		{
			this.Logger.LogError(exception, "An error occurred while generating thumbnail for media file '{MediaFileId}'.", message.MediaFileId);
		}
	}

	private async Task GenerateImageThumbnailAsync(MediaFile mediaFile, string thumbnailPath, CancellationToken cancellationToken = default)
	{
		try
		{
			thumbnailPath.CreateDirectory();

			using var inputStream = File.OpenRead(mediaFile.Path);
			using var outputStream = File.Open(thumbnailPath, FileMode.Create);
			using var inputImage = await Image.LoadAsync(inputStream, cancellationToken);

			inputImage.Mutate(x => x.Resize(new ResizeOptions
			{
				Size = new Size(256, 256),
				Mode = ResizeMode.Crop,
				Position = AnchorPositionMode.Center,
			}));

			await inputImage.SaveAsJpegAsync(outputStream, cancellationToken);
		}
		catch (Exception exception)
		{
			this.Logger.LogError(exception, "An error occurred while generating thumbnail for image media file '{MediaFileId}'.", mediaFile.Id);
		}
	}

	private Task GenerateDocumentThumbnailAsync(MediaFile mediaFile, string thumbnailPath, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}

	private Task GenerateVideoThumbnailAsync(MediaFile mediaFile, string thumbnailPath, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}
}
