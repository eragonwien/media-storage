namespace MediaStorage.Api.Features.Updates;

public record UpdateCheckResult(
    bool IsAvailable,
    string CurrentVersion,
    string? NewVersion,
    string? ReleaseNotes = null,
    string? ErrorMessage = null);

public interface IVelopackUpdateService
{
    Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default);
    Task<bool> DownloadAndApplyUpdateAsync(CancellationToken ct = default);
}
