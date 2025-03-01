
using MediaStorage.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Workers;

public sealed class MasterWorker(
	ILogger<MasterWorker> logger,
	IServiceProvider serviceProvider)
	: BackgroundService
{
	public ILogger<MasterWorker> Logger { get; } = logger;
	public IServiceProvider ServiceProvider { get; } = serviceProvider;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		await this.MigrateDatabaseAsync(stoppingToken);
	}

	private async Task MigrateDatabaseAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			using var scope = ServiceProvider.CreateScope();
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
