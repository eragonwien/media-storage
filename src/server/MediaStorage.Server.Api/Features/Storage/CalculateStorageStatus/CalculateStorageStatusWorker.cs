
namespace MediaStorage.Server.Api.Features.Storage.CalculateStorageStatus;

public sealed class CalculateStorageStatusWorker(
	ILogger<CalculateStorageStatusWorker> logger,
	IServiceProvider serviceProvider)
	: BackgroundService
{
	private ILogger<CalculateStorageStatusWorker> Logger { get; } = logger;

	private IServiceProvider ServiceProvider { get; } = serviceProvider;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				using var scope = this.ServiceProvider.CreateScope();
				var service = scope.ServiceProvider.GetRequiredService<ICalculateStorageStatusService>();

				await service.CalculateAsync(stoppingToken);
				await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
			}
			catch (OperationCanceledException)
			{
				this.Logger.LogWarning("Calculation of storage status is cancelled");
			}
			catch (Exception exception)
			{
				this.Logger.LogError(exception, "Error occurred on calculating storage status");
			}
		}
	}
}
