using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Velopack;
using Velopack.Sources;

namespace MediaStorage.Api.Features.Updates;

public class VelopackUpdateService : IVelopackUpdateService
{
    private readonly ILogger<VelopackUpdateService> _logger;
    private readonly IConfiguration _config;

    public VelopackUpdateService(ILogger<VelopackUpdateService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
    {
        try
        {
            var repoUrl = _config["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage";
            var source = new GithubUpdateSource(repoUrl, accessToken: null, prerelease: false);
            var mgr = new UpdateManager(source);

            if (!mgr.IsInstalled)
            {
                _logger.LogInformation("Velopack is not running in packaged/installed mode. Skipping update check.");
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
            _logger.LogError(ex, "Failed to check for updates from Velopack GitHub source.");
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
            var repoUrl = _config["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage";
            var source = new GithubUpdateSource(repoUrl, accessToken: null, prerelease: false);
            var mgr = new UpdateManager(source);

            if (!mgr.IsInstalled)
            {
                _logger.LogWarning("Cannot apply update: Velopack is not running in packaged/installed mode.");
                return false;
            }

            var update = await mgr.CheckForUpdatesAsync();
            if (update == null)
            {
                _logger.LogInformation("No update available to apply.");
                return false;
            }

            _logger.LogInformation("Downloading Velopack update {Version} from GitHub...", update.TargetFullRelease?.Version);
            await mgr.DownloadUpdatesAsync(update, cancelToken: ct);

            _logger.LogInformation("Applying update and restarting service...");
            mgr.ApplyUpdatesAndRestart(update);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download and apply Velopack update.");
            return false;
        }
    }
}
