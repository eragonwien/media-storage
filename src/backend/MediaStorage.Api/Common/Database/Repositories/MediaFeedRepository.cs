using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Common.Database.Repositories;

public class MediaFeedRepository(MediaStorageDbContext dbContext) : IMediaFeedRepository
{
    public async Task<List<MediaEntity>> GetFeedAsync(
        string userId,
        int pageSize,
        long? beforeTimestampUtc,
        string? filterMimePrefix,
        CancellationToken ct = default)
    {
        var query = dbContext.MediaFiles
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
        return await dbContext.MediaFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == mediaId && m.UserId == userId, ct);
    }

    public async Task<MediaEntity?> GetByIdForAdminAsync(string mediaId, CancellationToken ct = default)
    {
        return await dbContext.MediaFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == mediaId, ct);
    }

    public async Task UpdateThumbnailAsync(
        string mediaId,
        string thumbnailPath,
        int? width,
        int? height,
        CancellationToken ct = default)
    {
        var media = await dbContext.MediaFiles.FirstOrDefaultAsync(m => m.Id == mediaId, ct);
        if (media != null)
        {
            media.ThumbnailPath = thumbnailPath;
            if (width.HasValue) media.Width = width;
            if (height.HasValue) media.Height = height;
            await dbContext.SaveChangesAsync(ct);
        }
    }
}
