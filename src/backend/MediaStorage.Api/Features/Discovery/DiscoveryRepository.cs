using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database;

namespace MediaStorage.Api.Features.Discovery;

public class DiscoveryRepository : IDiscoveryRepository
{
    private readonly MediaStorageDbContext _dbContext;

    public DiscoveryRepository(MediaStorageDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(long totalFiles, long totalBytes)> GetUserStorageStatsAsync(string userId, CancellationToken ct = default)
    {
        var query = _dbContext.MediaFiles.AsNoTracking().Where(m => m.UserId == userId);
        var totalFiles = await query.LongCountAsync(ct);
        var totalBytes = totalFiles > 0 ? await query.SumAsync(m => m.FileSize, ct) : 0L;

        return (totalFiles, totalBytes);
    }
}
