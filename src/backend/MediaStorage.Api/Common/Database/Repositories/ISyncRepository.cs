using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Common.Database.Repositories;

public interface ISyncRepository
{
    Task EnsureUserAndDeviceAsync(
        string userId,
        string email,
        string? displayName,
        string? pictureUrl,
        string? deviceId,
        long nowUtc,
        CancellationToken ct = default);

    Task<Dictionary<string, string>> GetExistingHashesForUserAsync(
        string userId,
        IEnumerable<string> hashes,
        CancellationToken ct = default);

    Task SaveMediaAsync(MediaEntity media, CancellationToken ct = default);

    Task UpdateThumbnailInfoAsync(
        string mediaId,
        string thumbnailPath,
        int? width,
        int? height,
        CancellationToken ct = default);
}
