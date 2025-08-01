namespace MediaStorage.Api.Features.Uploads.RemoveIdleUploads;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared.Common.Enums;
using Microsoft.EntityFrameworkCore;

public sealed class RemoveIdleUploadsWorker(
    ILogger<RemoveIdleUploadsWorker> logger,
    IServiceProvider serviceProvider,
    IConfiguration configuration)
    : BackgroundService
{
    public ILogger<RemoveIdleUploadsWorker> Logger { get; } = logger;

    public IServiceProvider ServiceProvider { get; } = serviceProvider;

    public IConfiguration Configuration { get; } = configuration;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        MasterWorker.DatabaseMigrationEvent.WaitOne();

        while (await this.WaitToReadAsync(stoppingToken))
        {
            await this.RemoveIdleUploadsAsync(stoppingToken);
        }
    }

    private async Task<bool> WaitToReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = this.ServiceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();

            while (!await this.QueryIdleUploads(db).AnyAsync(cancellationToken))
            {
                await Task.Delay(TimeSpan.FromMinutes(this.Configuration.UploadIdleCheckIntervalMinutes()), cancellationToken);
            }

            return true;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }

    private async Task RemoveIdleUploadsAsync(CancellationToken cancellationToken = default)
    {
        using var scope = this.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();

        var uploads = await this.QueryIdleUploads(db)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        foreach (var upload in uploads)
        {
            // Remove the upload directory.
            var uploadDirectory = Path.GetDirectoryName(upload.Path);

            if (Directory.Exists(uploadDirectory))
            {
                Directory.Delete(uploadDirectory, true);
            }

            // Remove the upload from the database.
            db.Uploads.Remove(upload);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Upload> QueryIdleUploads(MediaStorageDbContext db)
    {
        var expirationDate = DateTime.UtcNow.AddMinutes(this.Configuration.UploadIdleMinutes() * -1);
        return db.Uploads
            .Where(x => x.State == UploadState.Initialized || x.State == UploadState.ContentReady)
            .Where(x => x.Created < expirationDate);
    }
}
