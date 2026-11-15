namespace MediaStorage.Api.Features.DisasterRecovery;

public record RebuildReport(int UsersProcessed, int FilesScanned, int FilesRestored, int Errors);

public interface IDisasterRecoveryService
{
    Task<RebuildReport> RebuildDatabaseFromStorageAsync(CancellationToken ct = default);
}
