using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Api.Common.Database.Repositories;

public class DiscoveryRepository(MediaStorageDbContext dbContext) : IDiscoveryRepository
{
    public async Task<(long totalFiles, long totalBytes)> GetUserStorageStatsAsync(string userId, CancellationToken ct = default)
    {
        var query = dbContext.MediaFiles.AsNoTracking().Where(m => m.UserId == userId);
        var totalFiles = await query.LongCountAsync(ct);
        var totalBytes = totalFiles > 0 ? await query.SumAsync(m => m.FileSize, ct) : 0L;

        return (totalFiles, totalBytes);
    }
}
