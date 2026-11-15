using MediaStorage.Api.Data.Models;

namespace MediaStorage.Api.Data;

public interface IMediaRepository
{
    Task UpsertUserAsync(UserEntity user, CancellationToken ct = default);
    Task<UserEntity?> GetUserByIdAsync(string userId, CancellationToken ct = default);
    Task<UserEntity?> GetUserByEmailAsync(string email, CancellationToken ct = default);
    Task UpsertDeviceAsync(DeviceEntity device, CancellationToken ct = default);
    Task<Dictionary<string, string>> GetExistingHashesForUserAsync(string userId, IEnumerable<string> hashes, CancellationToken ct = default);
    Task InsertMediaAsync(MediaEntity media, CancellationToken ct = default);
    Task<MediaEntity?> GetMediaByIdAsync(string mediaId, string userId, CancellationToken ct = default);
    Task<List<MediaEntity>> GetMediaFeedAsync(string userId, int pageSize, long? beforeTimestampUtc, string? filterMimePrefix, CancellationToken ct = default);
    Task UpdateThumbnailPathAsync(string mediaId, string thumbnailPath, int? width, int? height, CancellationToken ct = default);
    Task<(long totalFiles, long totalBytes)> GetUserStorageStatsAsync(string userId, CancellationToken ct = default);
    Task<bool> MediaExistsByHashAsync(string userId, string contentHash, CancellationToken ct = default);
}
