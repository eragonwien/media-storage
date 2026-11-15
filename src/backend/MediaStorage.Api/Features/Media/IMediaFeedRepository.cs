using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Features.Media;

public interface IMediaFeedRepository
{
    Task<List<MediaEntity>> GetFeedAsync(
        string userId,
        int pageSize,
        long? beforeTimestampUtc,
        string? filterMimePrefix,
        CancellationToken ct = default);

    Task<MediaEntity?> GetByIdAsync(
        string mediaId,
        string userId,
        CancellationToken ct = default);

    Task UpdateThumbnailAsync(
        string mediaId,
        string thumbnailPath,
        int? width,
        int? height,
        CancellationToken ct = default);
}
