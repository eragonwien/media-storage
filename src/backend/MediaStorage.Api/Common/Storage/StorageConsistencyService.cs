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

public class StorageConsistencyService : IStorageConsistencyService, IStorageRebuilder
{
    private readonly MediaStorageDbContext _dbContext;
    private readonly IStorageManager _storage;
    private readonly IThumbnailService _thumbnailService;
    private readonly StorageOptions _storageOptions;
    private readonly ILogger<StorageConsistencyService> _logger;

    public StorageConsistencyService(
        MediaStorageDbContext dbContext,
        IStorageManager storage,
        IThumbnailService thumbnailService,
        IOptions<StorageOptions> storageOptions,
        ILogger<StorageConsistencyService> logger)
    {
        _dbContext = dbContext;
        _storage = storage;
        _thumbnailService = thumbnailService;
        _storageOptions = storageOptions.Value;
        _logger = logger;
    }

    public async Task<ConsistencyScanReport> ScanConsistencyAsync(CancellationToken ct = default)
    {
        var report = new ConsistencyScanReport();
        var basePath = _storageOptions.GetResolvedBasePath();
        var usersDir = Path.Combine(basePath, "users");

        // 1. Gather all database records
        var dbMediaList = await _dbContext.MediaFiles
            .AsNoTracking()
            .ToListAsync(ct);

        report.TotalRecordsInDatabase = dbMediaList.Count;

        var dbByHashAndUser = dbMediaList
            .GroupBy(m => $"{m.UserEmail.ToLowerInvariant()}:{m.ContentHash.ToLowerInvariant()}")
            .ToDictionary(g => g.Key, g => g.First());

        // 2. Walk filesystem under users/
        var diskFiles = new List<DiskMediaFileItem>();
        if (Directory.Exists(usersDir))
        {
            var userDirs = Directory.GetDirectories(usersDir);
            foreach (var userDir in userDirs)
            {
                ct.ThrowIfCancellationRequested();
                var userFolder = Path.GetFileName(userDir);
                var mediaDir = Path.Combine(userDir, "media");
                if (!Directory.Exists(mediaDir)) continue;

                var files = Directory.GetFiles(mediaDir, "*.*", SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    var fileName = fileInfo.Name;
                    var hashWithoutExt = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
                    var relPath = _storage.GetRelativePath(file);
                    var inferredDate = ExtractInferredDate(file, fileInfo);

                    diskFiles.Add(new DiskMediaFileItem
                    {
                        FilePath = file,
                        UserEmail = userFolder,
                        ContentHash = hashWithoutExt,
                        FileName = fileName,
                        FileSize = fileInfo.Length,
                        InferredCreationDateUtc = inferredDate,
                        RelativeStoragePath = relPath
                    });
                }
            }
        }

        report.TotalFilesOnDisk = diskFiles.Count;

        // 3. Compare disk files against DB
        var matchedDbIds = new HashSet<string>();
        foreach (var diskItem in diskFiles)
        {
            var key = $"{diskItem.UserEmail.ToLowerInvariant()}:{diskItem.ContentHash.ToLowerInvariant()}";
            if (dbByHashAndUser.TryGetValue(key, out var matchedEntity))
            {
                matchedDbIds.Add(matchedEntity.Id);
                report.ConsistentCount++;

                // Check size discrepancy
                if (matchedEntity.FileSize > 0 && matchedEntity.FileSize != diskItem.FileSize)
                {
                    report.Discrepancies.Add(new ConsistencyDiscrepancy
                    {
                        ItemKey = matchedEntity.Id,
                        Description = $"File size mismatch for {diskItem.FileName} (DB: {matchedEntity.FileSize} bytes, Disk: {diskItem.FileSize} bytes)",
                        Severity = "Warning"
                    });
                }
            }
            else
            {
                report.OrphanFiles.Add(diskItem);
                report.Discrepancies.Add(new ConsistencyDiscrepancy
                {
                    ItemKey = diskItem.RelativeStoragePath,
                    Description = $"Orphan file on disk not present in database: {diskItem.RelativeStoragePath}",
                    Severity = "Warning"
                });
            }
        }

        // 4. Compare DB records against disk
        foreach (var entity in dbMediaList)
        {
            if (!matchedDbIds.Contains(entity.Id))
            {
                var absPath = _storage.GetAbsolutePath(entity.RelativeStoragePath);
                if (!File.Exists(absPath))
                {
                    report.MissingFiles.Add(new MissingMediaItem
                    {
                        MediaId = entity.Id,
                        UserEmail = entity.UserEmail,
                        FileName = entity.FileName,
                        ContentHash = entity.ContentHash,
                        ExpectedPath = entity.RelativeStoragePath
                    });

                    report.Discrepancies.Add(new ConsistencyDiscrepancy
                    {
                        ItemKey = entity.Id,
                        Description = $"Missing file on disk for DB record: {entity.FileName} (expected at {entity.RelativeStoragePath})",
                        Severity = "Error"
                    });
                }
            }
        }

        return report;
    }

    public async Task<int> RebuildIndexFromStorageAsync(string? customStorageRoot = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var basePath = !string.IsNullOrWhiteSpace(customStorageRoot)
            ? Path.GetFullPath(customStorageRoot)
            : _storageOptions.GetResolvedBasePath();

        var usersDir = Path.Combine(basePath, "users");
        if (!Directory.Exists(usersDir))
        {
            progress?.Report($"Storage directory '{usersDir}' does not exist. Nothing to rebuild.");
            return 0;
        }

        progress?.Report($"Starting storage scan at {usersDir} for database reconstruction...");
        var userDirs = Directory.GetDirectories(usersDir);
        var restoredCount = 0;

        foreach (var userDir in userDirs)
        {
            ct.ThrowIfCancellationRequested();
            var userEmail = Path.GetFileName(userDir);
            var mediaDir = Path.Combine(userDir, "media");
            if (!Directory.Exists(mediaDir)) continue;

            progress?.Report($"Scanning media for user: {userEmail}");

            // Ensure user entity exists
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
                progress?.Report($"Created missing user profile for {userEmail}");
            }

            var files = Directory.GetFiles(mediaDir, "*.*", SearchOption.AllDirectories);
            foreach (var filePath in files)
            {
                ct.ThrowIfCancellationRequested();
                var fileInfo = new FileInfo(filePath);
                var fileName = fileInfo.Name;
                var rawHash = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();

                // Compute real sha256 if filename isn't 64 hex characters
                string contentHash = rawHash;
                if (rawHash.Length != 64)
                {
                    using var sha = SHA256.Create();
                    using var fs = File.OpenRead(filePath);
                    contentHash = Convert.ToHexStringLower(sha.ComputeHash(fs));
                }

                // Check if already in DB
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
                restoredCount++;

                if (restoredCount % 50 == 0)
                {
                    await _dbContext.SaveChangesAsync(ct);
                    progress?.Report($"Restored {restoredCount} media items so far...");
                }
            }

            await _dbContext.SaveChangesAsync(ct);
        }

        progress?.Report($"Reconstruction complete! Total restored records: {restoredCount}");
        return restoredCount;
    }

    public Task<int> RebuildAsync(string? customStorageRoot = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        return RebuildIndexFromStorageAsync(customStorageRoot, progress, ct);
    }

    private static long ExtractInferredDate(string filePath, FileInfo fileInfo)
    {
        // 1. Try Image EXIF date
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

        // 2. Try inferring from directory path: .../media/YYYY/MM/...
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

        // 3. Fallback to file creation / last write time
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
