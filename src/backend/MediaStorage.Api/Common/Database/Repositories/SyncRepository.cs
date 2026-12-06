using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Common.Database.Repositories;

public class SyncRepository(MediaStorageDbContext dbContext) : ISyncRepository
{
    public async Task EnsureUserAndDeviceAsync(
        string userId,
        string email,
        string? displayName,
        string? pictureUrl,
        string? deviceId,
        long nowUtc,
        CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var existingUser = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId, ct);
        if (existingUser == null)
        {
            dbContext.Users.Add(new UserEntity
            {
                UserId = userId,
                Email = normalizedEmail,
                DisplayName = displayName,
                PictureUrl = pictureUrl,
                CreatedAtUtc = nowUtc,
                LastLoginUtc = nowUtc
            });
        }
        else
        {
            existingUser.Email = normalizedEmail;
            existingUser.DisplayName = displayName ?? existingUser.DisplayName;
            existingUser.PictureUrl = pictureUrl ?? existingUser.PictureUrl;
            existingUser.LastLoginUtc = nowUtc;
        }

        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            var existingDevice = await dbContext.Devices.FirstOrDefaultAsync(d => d.DeviceId == deviceId, ct);
            if (existingDevice == null)
            {
                dbContext.Devices.Add(new DeviceEntity
                {
                    DeviceId = deviceId,
                    UserId = userId,
                    DeviceName = deviceId,
                    LastSeenUtc = nowUtc
                });
            }
            else
            {
                existingDevice.UserId = userId;
                existingDevice.LastSeenUtc = nowUtc;
            }
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<Dictionary<string, string>> GetExistingHashesForUserAsync(
        string userId,
        IEnumerable<string> hashes,
        CancellationToken ct = default)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var hashList = hashes.Distinct().ToList();
        if (hashList.Count == 0) return result;

        const int batchSize = 500;
        for (int i = 0; i < hashList.Count; i += batchSize)
        {
            var batch = hashList.Skip(i).Take(batchSize).ToList();
            var matches = await dbContext.MediaFiles
                .AsNoTracking()
                .Where(m => m.UserId == userId && batch.Contains(m.ContentHash))
                .Select(m => new { m.ContentHash, m.Id })
                .ToListAsync(ct);

            foreach (var match in matches)
            {
                result[match.ContentHash] = match.Id;
            }
        }

        return result;
    }

    public async Task SaveMediaAsync(MediaEntity media, CancellationToken ct = default)
    {
        var existing = await dbContext.MediaFiles
            .FirstOrDefaultAsync(m => m.UserId == media.UserId && m.ContentHash == media.ContentHash, ct);

        if (existing != null)
        {
            existing.UploadedDateUtc = media.UploadedDateUtc;
            existing.RelativeStoragePath = media.RelativeStoragePath;
        }
        else
        {
            dbContext.MediaFiles.Add(media);
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateThumbnailInfoAsync(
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
