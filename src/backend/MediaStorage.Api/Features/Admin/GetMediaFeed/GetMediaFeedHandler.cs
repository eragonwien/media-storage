using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Database.Projections;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetMediaFeed;

public sealed class GetMediaFeedHandler(
    MediaStorageDbContext dbContext) : IQueryHandler<GetMediaFeedQuery, List<MediaItemDto>>
{
    public async Task<List<MediaItemDto>> HandleAsync(GetMediaFeedQuery query, CancellationToken ct = default)
    {
        var mediaQuery = dbContext.MediaFiles
            .AsNoTracking()
            .Include(m => m.Device)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.UserEmail))
        {
            var emailLower = query.UserEmail.Trim().ToLowerInvariant();
            mediaQuery = mediaQuery.Where(m => m.UserEmail.ToLower() == emailLower);
        }

        if (!string.IsNullOrWhiteSpace(query.FilterType))
        {
            if (query.FilterType.Equals("photos", StringComparison.OrdinalIgnoreCase))
            {
                mediaQuery = mediaQuery.Where(m => m.MimeType.StartsWith("image/"));
            }
            else if (query.FilterType.Equals("videos", StringComparison.OrdinalIgnoreCase))
            {
                mediaQuery = mediaQuery.Where(m => m.MimeType.StartsWith("video/"));
            }
        }

        if (!string.IsNullOrWhiteSpace(query.SearchQuery))
        {
            var search = query.SearchQuery.Trim().ToLower();
            mediaQuery = mediaQuery.Where(m =>
                m.FileName.ToLower().Contains(search) || m.ContentHash.ToLower().Contains(search));
        }

        var skip = Math.Max(0, query.Page - 1) * query.PageSize;

        return await mediaQuery
            .OrderByDescending(m => m.CreationDateUtc)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(MediaItemProjections.ToDto)
            .ToListAsync(ct);
    }
}
