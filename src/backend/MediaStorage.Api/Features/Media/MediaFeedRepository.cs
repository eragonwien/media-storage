using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Features.Media;

public class MediaFeedRepository : IMediaFeedRepository
{
    private readonly MediaStorageDbContext _dbContext;

    public MediaFeedRepository(MediaStorageDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<MediaEntity>> GetFeedAsync(
        string userId,
        int pageSize,
        long? beforeTimestampUtc,
        string? filterMimePrefix,
        CancellationToken ct = default)
    {
        var query = _dbContext.MediaFiles
            .AsNoTracking()
            .Where(m => m.UserId == userId);

        if (beforeTimestampUtc.HasValue)
        {
            query = query.Where(m => m.CreationDateUtc < beforeTimestampUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(filterMimePrefix))
        {
            var prefix = filterMimePrefix.Trim();
            query = query.Where(m => m.MimeType.StartsWith(prefix));
        }

        return await query
            .OrderByDescending(m => m.CreationDateUtc)
            .Take(Math.Clamp(pageSize, 1, 500))
            .ToListAsync(ct);
    }

    public async Task<MediaEntity?> GetByIdAsync(string mediaId, string userId, CancellationToken ct = default)
    {
        return await _dbContext.MediaFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == mediaId && m.UserId == userId, ct);
    }

    public async Task UpdateThumbnailAsync(
        string mediaId,
        string thumbnailPath,
        int? width,
        int? height,
        CancellationToken ct = default)
    {
        var media = await _dbContext.MediaFiles.FirstOrDefaultAsync(m => m.Id == mediaId, ct);
        if (media != null)
        {
            media.ThumbnailPath = thumbnailPath;
            if (width.HasValue) media.Width = width;
            if (height.HasValue) media.Height = height;
            await _dbContext.SaveChangesAsync(ct);
        }
    }
}
