using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Common.Database.Repositories;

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

    Task<MediaEntity?> GetByIdForAdminAsync(
        string mediaId,
        CancellationToken ct = default);

    Task UpdateThumbnailAsync(
        string mediaId,
        string thumbnailPath,
        int? width,
        int? height,
        CancellationToken ct = default);
}
