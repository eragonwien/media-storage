using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using MediaStorage.Api.Common.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Database.Entities;
using MediaStorage.Api.Common.Imaging;

namespace MediaStorage.Api.Common.Storage;

public interface IStorageRebuilder
{
    Task<int> RebuildAsync(string? customStorageRoot = null, IProgress<string>? progress = null, CancellationToken ct = default);
}

public class StorageRebuilder : IStorageRebuilder
{
    private readonly MediaStorageDbContext _dbContext;
    private readonly IStorageManager _storage;
    private readonly IThumbnailService _thumbnailService;
    private readonly StorageOptions _storageOptions;
    private readonly ILogger<StorageRebuilder> _logger;

    public StorageRebuilder(
        MediaStorageDbContext dbContext,
        IStorageManager storage,
        IThumbnailService thumbnailService,
        IOptions<StorageOptions> storageOptions,
        ILogger<StorageRebuilder> logger)
    {
        _dbContext = dbContext;
        _storage = storage;
        _thumbnailService = thumbnailService;
        _storageOptions = storageOptions.Value;
        _logger = logger;
    }

    public async Task<int> RebuildAsync(string? customStorageRoot = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var basePath = !string.IsNullOrWhiteSpace(customStorageRoot)
            ? Path.GetFullPath(customStorageRoot)
            : _storageOptions.GetResolvedBasePath();

        var usersDir = Path.Combine(basePath, "users");
        if (!Directory.Exists(usersDir))
        {
            progress?.Report($"Storage users directory '{usersDir}' not found. Nothing to rebuild.");
            return 0;
        }

        progress?.Report($"Scanning {usersDir} for disaster recovery re-indexing...");
        var userDirs = Directory.GetDirectories(usersDir);
        int totalRestored = 0;

        foreach (var userDir in userDirs)
        {
            ct.ThrowIfCancellationRequested();
            var userEmail = Path.GetFileName(userDir);
            var mediaDir = Path.Combine(userDir, "media");
            if (!Directory.Exists(mediaDir)) continue;

            progress?.Report($"Processing user: {userEmail}");

            var userEntity = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == userEmail.ToLower(), ct);

            if (userEntity == null)
            {
                userEntity = new UserEntity
                {
                    UserId = Guid.NewGuid().ToString(),
                    Email = userEmail,
                    DisplayName = userEmail.Split('@').FirstOrDefault() ?? userEmail,
                    CreatedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    LastLoginUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };
                _dbContext.Users.Add(userEntity);
                await _dbContext.SaveChangesAsync(ct);
                progress?.Report($"Created user entity for: {userEmail}");
            }

            var files = Directory.GetFiles(mediaDir, "*.*", SearchOption.AllDirectories);
            foreach (var filePath in files)
            {
                ct.ThrowIfCancellationRequested();
                var fileInfo = new FileInfo(filePath);
                var fileName = fileInfo.Name;
                var rawHash = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();

                string contentHash = rawHash;
                if (rawHash.Length != 64)
                {
                    using var sha = SHA256.Create();
                    using var fs = File.OpenRead(filePath);
                    contentHash = Convert.ToHexStringLower(sha.ComputeHash(fs));
                }

                var exists = await _dbContext.MediaFiles
                    .AnyAsync(m => m.UserId == userEntity.UserId && m.ContentHash == contentHash, ct);

                if (exists) continue;

                var relativePath = _storage.GetRelativePath(filePath);
                var mimeType = DetermineMimeType(filePath);
                var creationDateUtc = ExtractInferredDate(filePath, fileInfo);

                int? width = null;
                int? height = null;
                string? thumbRelPath = null;

                if (mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var thumbAbsPath = _storage.ResolveUserThumbnailPath(userEmail, 256, contentHash);
                        var thumbResult = await _thumbnailService.GenerateThumbnailAsync(filePath, thumbAbsPath, mimeType, 256, ct);
                        if (thumbResult != null)
                        {
                            width = thumbResult.Width;
                            height = thumbResult.Height;
                            thumbRelPath = _storage.GetRelativePath(thumbResult.ThumbnailPath);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to generate thumbnail for {FilePath}", filePath);
                    }
                }

                var mediaEntity = new MediaEntity
                {
                    Id = Guid.NewGuid().ToString(),
                    UserId = userEntity.UserId,
                    UserEmail = userEmail,
                    ContentHash = contentHash,
                    FileName = fileName,
                    MimeType = mimeType,
                    FileSize = fileInfo.Length,
                    CreationDateUtc = creationDateUtc,
                    UploadedDateUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    RelativeStoragePath = relativePath,
                    ThumbnailPath = thumbRelPath,
                    Width = width,
                    Height = height,
                    DeviceId = "disaster-recovery-rebuild"
                };

                _dbContext.MediaFiles.Add(mediaEntity);
                totalRestored++;

                if (totalRestored % 50 == 0)
                {
                    await _dbContext.SaveChangesAsync(ct);
                    progress?.Report($"Rebuilt {totalRestored} media records...");
                }
            }

            await _dbContext.SaveChangesAsync(ct);
        }

        progress?.Report($"Reconstruction finished! Restored {totalRestored} files into SQLite.");
        return totalRestored;
    }

    private static long ExtractInferredDate(string filePath, FileInfo fileInfo)
    {
        try
        {
            var ext = fileInfo.Extension.ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg" or ".png" or ".webp")
            {
                using var image = Image.Load(filePath);
                if (image.Metadata.ExifProfile != null)
                {
                    if (image.Metadata.ExifProfile.TryGetValue(ExifTag.DateTimeOriginal, out var tagVal) && tagVal.Value != null)
                    {
                        var str = tagVal.Value.ToString();
                        if (DateTime.TryParseExact(str, "yyyy:MM:dd HH:mm:ss", null, System.Globalization.DateTimeStyles.AssumeUniversal, out var dt))
                        {
                            return new DateTimeOffset(dt, TimeSpan.Zero).ToUnixTimeMilliseconds();
                        }
                    }
                }
            }
        }
        catch
        {
            // fallback
        }

        try
        {
            var parts = filePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            for (int i = 0; i < parts.Length - 2; i++)
            {
                if (string.Equals(parts[i], "media", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(parts[i + 1], out var year) && year >= 1970 && year <= 2100 &&
                    int.TryParse(parts[i + 2], out var month) && month >= 1 && month <= 12)
                {
                    var dt = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
                    return new DateTimeOffset(dt).ToUnixTimeMilliseconds();
                }
            }
        }
        catch
        {
            // fallback
        }

        var bestTime = fileInfo.CreationTimeUtc < fileInfo.LastWriteTimeUtc
            ? fileInfo.CreationTimeUtc
            : fileInfo.LastWriteTimeUtc;

        return new DateTimeOffset(bestTime).ToUnixTimeMilliseconds();
    }

    private static string DetermineMimeType(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".heic" or ".heif" => "image/heif",
            ".mp4" => "video/mp4",
            ".mov" => "video/quicktime",
            ".mkv" => "video/x-matroska",
            ".webm" => "video/webm",
            ".avi" => "video/x-msvideo",
            _ => "application/octet-stream"
        };
    }
}
