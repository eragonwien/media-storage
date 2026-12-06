namespace MediaStorage.Api.Common.Database.Repositories;

public interface IDiscoveryRepository
{
    Task<(long totalFiles, long totalBytes)> GetUserStorageStatsAsync(string userId, CancellationToken ct = default);
}
