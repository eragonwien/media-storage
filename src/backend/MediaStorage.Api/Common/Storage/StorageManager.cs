using Microsoft.Extensions.Options;
using MediaStorage.Api.Common.Configuration;

namespace MediaStorage.Api.Common.Storage;

public class StorageManager : IStorageManager
{
    private readonly string _baseStoragePath;

    public StorageManager(IOptions<StorageOptions> options)
    {
        _baseStoragePath = options.Value.GetResolvedBasePath();
        if (!Directory.Exists(_baseStoragePath))
        {
            Directory.CreateDirectory(_baseStoragePath);
        }
    }

    public string SanitizeEmailForPath(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email cannot be empty", nameof(email));
        }

        var normalized = email.Trim().ToLowerInvariant();
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Concat(normalized.Select(c => invalidChars.Contains(c) ? '_' : c));
    }

    public string ResolveUserMediaPath(string userEmail, long creationDateUtc, string contentHash, string fileName)
    {
        var sanitizedEmail = SanitizeEmailForPath(userEmail);
        var dt = creationDateUtc > 0 
            ? DateTimeOffset.FromUnixTimeMilliseconds(creationDateUtc).UtcDateTime 
            : DateTime.UtcNow;

        var year = dt.ToString("yyyy");
        var month = dt.ToString("MM");
        var normalizedHash = contentHash.Trim().ToLowerInvariant();
        var prefix = normalizedHash.Length >= 2 ? normalizedHash[..2] : "00";
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(ext))
        {
            ext = ".bin";
        }

        var relative = Path.Combine("users", sanitizedEmail, "media", year, month, prefix, $"{normalizedHash}{ext}");
        return Path.Combine(_baseStoragePath, relative);
    }

    public string ResolveUserThumbnailPath(string userEmail, int targetSize, string contentHash)
    {
        var sanitizedEmail = SanitizeEmailForPath(userEmail);
        var normalizedHash = contentHash.Trim().ToLowerInvariant();
        var prefix = normalizedHash.Length >= 2 ? normalizedHash[..2] : "00";
        var sizeDir = targetSize.ToString();

        var relative = Path.Combine("users", sanitizedEmail, "thumbs", sizeDir, prefix, $"{normalizedHash}.webp");
        return Path.Combine(_baseStoragePath, relative);
    }

    public string GetAbsolutePath(string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            return relativePath;
        }
        return Path.Combine(_baseStoragePath, relativePath);
    }

    public string GetRelativePath(string fullPath)
    {
        return Path.GetRelativePath(_baseStoragePath, fullPath).Replace('\\', '/');
    }

    public (long totalBytes, long freeBytes) GetStorageCapacity()
    {
        try
        {
            var driveInfo = new DriveInfo(Path.GetPathRoot(_baseStoragePath) ?? "/");
            return (driveInfo.TotalSize, driveInfo.AvailableFreeSpace);
        }
        catch
        {
            return (1_000_000_000_000L, 500_000_000_000L);
        }
    }
}
