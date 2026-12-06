using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Media.GetMediaFeed;

public sealed class GetMediaFeedHandler(
    IMediaFeedRepository repository) : IQueryHandler<GetMediaFeedQuery, MediaFeedResponse>
{
    public async Task<MediaFeedResponse> HandleAsync(GetMediaFeedQuery query, CancellationToken ct = default)
    {
        var pageSize = query.Request.PageSize <= 0 ? 50 : Math.Min(query.Request.PageSize, 200);

        long? cursorTimestamp = null;
        if (!string.IsNullOrWhiteSpace(query.Request.Cursor) && long.TryParse(query.Request.Cursor, out var parsedCursor))
        {
            cursorTimestamp = parsedCursor;
        }

        var items = await repository.GetFeedAsync(
            query.Identity.UserId,
            pageSize + 1,
            cursorTimestamp,
            string.IsNullOrWhiteSpace(query.Request.FilterMimePrefix) ? null : query.Request.FilterMimePrefix,
            ct);

        var hasMore = items.Count > pageSize;
        var resultItems = items.Take(pageSize).ToList();

        var response = new MediaFeedResponse
        {
            HasMore = hasMore,
            NextCursor = resultItems.Count > 0 ? resultItems[^1].CreationDateUtc.ToString() : string.Empty
        };

        foreach (var entity in resultItems)
        {
            response.Items.Add(new MediaItemDto
            {
                Id = entity.Id,
                ContentHash = entity.ContentHash,
                FileName = entity.FileName,
                MimeType = entity.MimeType,
                FileSize = entity.FileSize,
                CreationDateUtc = entity.CreationDateUtc,
                Width = entity.Width ?? 0,
                Height = entity.Height ?? 0,
                DurationMs = entity.DurationMs ?? 0,
                ThumbnailUrl = entity.ThumbnailPath ?? string.Empty
            });
        }

        return response;
    }
}
