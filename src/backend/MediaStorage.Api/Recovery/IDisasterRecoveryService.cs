namespace MediaStorage.Api.Recovery;

public record RebuildReport(int UsersProcessed, int FilesScanned, int FilesRestored, int Errors);

public interface IDisasterRecoveryService
{
    Task<RebuildReport> RebuildDatabaseFromStorageAsync(CancellationToken ct = default);
}
