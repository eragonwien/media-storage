using Velopack;
using Velopack.Sources;

namespace MediaStorage.Api.Common.Updates;

public class VelopackUpdateService(
    ILogger<VelopackUpdateService> logger,
    IConfiguration config) : IVelopackUpdateService
{
    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
    {
        try
        {
            var repoUrl = config["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage";
            var source = new GithubSource(repoUrl, accessToken: null, prerelease: false);
            var mgr = new UpdateManager(source);

            if (!mgr.IsInstalled)
            {
                logger.LogInformation("Velopack is not running in packaged/installed mode. Skipping update check.");
                return new UpdateCheckResult(
                    IsAvailable: false,
                    CurrentVersion: "development",
                    NewVersion: null);
            }

            var currentVersionStr = mgr.CurrentVersion?.ToFullString() ?? "unknown";
            var update = await mgr.CheckForUpdatesAsync();
            if (update == null)
            {
                return new UpdateCheckResult(
                    IsAvailable: false,
                    CurrentVersion: currentVersionStr,
                    NewVersion: null);
            }

            return new UpdateCheckResult(
                IsAvailable: true,
                CurrentVersion: currentVersionStr,
                NewVersion: update.TargetFullRelease?.Version?.ToFullString() ?? "unknown");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to check for updates from Velopack GitHub source.");
            return new UpdateCheckResult(
                IsAvailable: false,
                CurrentVersion: "unknown",
                NewVersion: null,
                ErrorMessage: ex.Message);
        }
    }

    public async Task<bool> DownloadAndApplyUpdateAsync(CancellationToken ct = default)
    {
        try
        {
            var repoUrl = config["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage";
            var source = new GithubSource(repoUrl, accessToken: null, prerelease: false);
            var mgr = new UpdateManager(source);

            if (!mgr.IsInstalled)
            {
                logger.LogWarning("Cannot apply update: Velopack is not running in packaged/installed mode.");
                return false;
            }

            var update = await mgr.CheckForUpdatesAsync();
            if (update == null)
            {
                logger.LogInformation("No update available to apply.");
                return false;
            }

            logger.LogInformation("Downloading Velopack update {Version} from GitHub...", update.TargetFullRelease?.Version);
            await mgr.DownloadUpdatesAsync(update, cancelToken: ct);

            logger.LogInformation("Applying update and restarting service...");
            mgr.ApplyUpdatesAndRestart(update);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to download and apply Velopack update.");
            return false;
        }
    }
}
