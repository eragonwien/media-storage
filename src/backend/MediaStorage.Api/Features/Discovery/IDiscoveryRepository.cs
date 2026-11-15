namespace MediaStorage.Api.Features.Discovery;

public interface IDiscoveryRepository
{
    Task<(long totalFiles, long totalBytes)> GetUserStorageStatsAsync(string userId, CancellationToken ct = default);
}
