namespace MediaStorage.Api.Common.Updates;

/// <summary>
/// Checks for Velopack updates during host startup and applies + restarts if a newer release is available.
/// </summary>
public sealed class StartupUpdateHostedService(
    IVelopackUpdateService updateService,
    ILogger<StartupUpdateHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var check = await updateService.CheckForUpdatesAsync(cancellationToken);
            if (!check.IsAvailable)
            {
                return;
            }

            logger.LogInformation(
                "Update {NewVersion} available (current: {CurrentVersion}). Downloading and applying...",
                check.NewVersion,
                check.CurrentVersion);

            var applied = await updateService.DownloadAndApplyUpdateAsync(cancellationToken);
            if (!applied)
            {
                logger.LogWarning("Startup update to {NewVersion} did not apply.", check.NewVersion);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Host startup was cancelled; ignore.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while checking for startup updates.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
