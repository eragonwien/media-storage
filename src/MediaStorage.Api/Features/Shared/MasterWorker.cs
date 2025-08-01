namespace MediaStorage.Api.Features.Shared;
using Microsoft.EntityFrameworkCore;

public sealed class MasterWorker(
    ILogger<MasterWorker> logger,
    IServiceProvider serviceProvider,
    IHostApplicationLifetime hostApplicationLifetime)
    : BackgroundService
{
    public static readonly ManualResetEvent DatabaseMigrationEvent = new(false);

    public ILogger<MasterWorker> Logger { get; } = logger;

    public IServiceProvider ServiceProvider { get; } = serviceProvider;

    public IHostApplicationLifetime HostApplicationLifetime { get; } = hostApplicationLifetime;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await this.MigrateDatabaseAsync(stoppingToken);
            DatabaseMigrationEvent.Set();
        }
        catch (Exception exception)
        {
            this.Logger.LogError(exception, "An error occurred.");
            this.HostApplicationLifetime.StopApplication();
        }
    }

    private async Task MigrateDatabaseAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = this.ServiceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();

            await db.Database.MigrateAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            this.Logger.LogError(exception, "An error occurred while migrating the database.");
            throw;
        }
    }
}
