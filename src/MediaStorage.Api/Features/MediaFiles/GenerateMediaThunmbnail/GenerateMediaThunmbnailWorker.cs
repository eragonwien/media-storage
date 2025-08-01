namespace MediaStorage.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Exceptions;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared.Common.Enums;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using System.Diagnostics;
using System.Threading.Channels;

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

            await db.Entry(mediaFile).Reference(x => x.Category).LoadAsync(cancellationToken);

            if (!mediaFile.Category!.HasThumbnailSupport())
            {
                this.Logger.LogInformation("Category of media file '{MediaFileId}' does not support thumbnail.", message.MediaFileId);
                return;
            }

            var thumbnailPath = this.Configuration.ThumbnailPath(mediaFile);

            if (File.Exists(thumbnailPath))
            {
                this.Logger.LogInformation("Thumbnail for media file '{MediaFileId}' already exists at '{ThumbnailPath}'.", mediaFile.Id, thumbnailPath);
                return;
            }


            switch (mediaFile.Category!.Type)
            {
                case CategoryType.Image:
                    await this.GenerateImageThumbnailAsync(mediaFile, thumbnailPath, cancellationToken);
                    this.Logger.LogInformation("Thumbnail of '{MediaFileId}' is generated at '{ThumbnailPath}'.", message.MediaFileId, thumbnailPath);
                    break;
                case CategoryType.Video:
                    await this.GenerateVideoThumbnailAsync(mediaFile, thumbnailPath, cancellationToken);
                    this.Logger.LogInformation("Thumbnail of '{MediaFileId}' is generated at '{ThumbnailPath}'.", message.MediaFileId, thumbnailPath);
                    break;
                case CategoryType.None:
                case CategoryType.Document:
                case CategoryType.Audio:
                case CategoryType.Other:
                case CategoryType.Unoccupied:
                default:
                    break;
            }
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

    private async Task GenerateVideoThumbnailAsync(MediaFile mediaFile, string thumbnailPath, CancellationToken cancellationToken = default)
    {
        var workingDirectoryPath = Path.Combine(this.Configuration.WorkingBaseDirectory(), Guid.NewGuid().ToString("D"));
        var workingMediaPath = Path.Combine(workingDirectoryPath, mediaFile.FileName);
        var workingThumbnailPath = Path.Combine(workingDirectoryPath, Path.GetFileName(thumbnailPath));

        try
        {
            // Copy the media file to the working directory.
            await mediaFile.Path.CopyToAsync(workingMediaPath, cancellationToken);

            // Generate thumbnail using ffmpeg.
            await GenerateVideoThumbnailAsync(workingDirectoryPath, Path.GetFileName(workingMediaPath), Path.GetFileName(workingThumbnailPath), cancellationToken);

            // Copy the generated thumbnail to the final destination.
            await workingThumbnailPath.CopyToAsync(thumbnailPath, cancellationToken);
        }
        catch (FfmpegCommandException exception)
        {
            this.Logger.LogError(exception, "The FFMPEG client exited with error on generating thumbnail for media file '{MediaFileId}'.", mediaFile.Id);
        }
        catch (Exception exception)
        {
            this.Logger.LogError(exception, "An error occurred while generating thumbnail for media file '{MediaFileId}'.", mediaFile.Id);
        }
        finally
        {
            // Clean up the working directory.
            Directory.Delete(workingDirectoryPath, true);
        }
    }

    private static async Task GenerateVideoThumbnailAsync(string workingDirectoryPath, string workingMediaFileName, string workingThumbnailFileName, CancellationToken cancellationToken = default)
    {
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"run --rm -it -v {workingDirectoryPath}:/config linuxserver/ffmpeg -y -i /config/{workingMediaFileName} -ss 00:00:01 -vframes 1 /config/{workingThumbnailFileName}",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var process = Process.Start(processStartInfo) ?? throw new InvalidOperationException("The FFMPEG client could not be started.");

        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            var errorMessage = await process.StandardError.ReadToEndAsync(cancellationToken);

            throw new FfmpegCommandException(process.ExitCode, errorMessage, processStartInfo);
        }
    }
}
