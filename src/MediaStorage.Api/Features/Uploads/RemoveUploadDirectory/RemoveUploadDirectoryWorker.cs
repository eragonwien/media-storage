namespace MediaStorage.Api.Features.Uploads.RemoveUploadDirectory;
using MediaStorage.Api.Features.Shared;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

public sealed class RemoveUploadDirectoryWorker(
    ILogger<RemoveUploadDirectoryWorker> logger,
    Channel<RemoveUploadDirectoryMessage> channel,
    IServiceProvider serviceProvider,
    IConfiguration configuration)
    : BackgroundService
{
    public ILogger<RemoveUploadDirectoryWorker> Logger { get; } = logger;

    public Channel<RemoveUploadDirectoryMessage> Channel { get; } = channel;

    public IServiceProvider ServiceProvider { get; } = serviceProvider;

    public IConfiguration Configuration { get; } = configuration;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        MasterWorker.DatabaseMigrationEvent.WaitOne();

        while (await this.Channel.Reader.WaitToReadAsync(stoppingToken))
        {
            while (this.Channel.Reader.TryRead(out var message))
            {
                await this.RemoveUploadDirectoryAsync(message, stoppingToken);
            }
        }
    }

    private async Task RemoveUploadDirectoryAsync(RemoveUploadDirectoryMessage message, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = this.ServiceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();

            var upload = await db.Uploads.SingleOrDefaultAsync(x => x.Id == message.UploadId, stoppingToken);

            if (upload == null)
            {
                this.Logger.LogWarning("Upload '{UploadId}' not found.", message.UploadId);
                return;
            }

            if (!upload.IsCompleted)
            {
                this.Logger.LogWarning("Upload '{UploadId}' has state '{State}' which is not eligible for this cleanup.", upload.Id, upload.State);
                return;
            }

            await db.Entry(upload).Reference(x => x.MediaFile).LoadAsync(stoppingToken);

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
