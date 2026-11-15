using System.IO.Hashing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Common.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Database.Entities;
using MediaStorage.Api.Common.Storage;
using SixLabors.ImageSharp;

namespace MediaStorage.Api.Features.DisasterRecovery;

public class DisasterRecoveryService : IDisasterRecoveryService
{
    private readonly StorageOptions _options;
    private readonly MediaStorageDbContext _dbContext;
    private readonly IStorageManager _storage;
    private readonly ILogger<DisasterRecoveryService> _logger;

    public DisasterRecoveryService(
        IOptions<StorageOptions> options,
        MediaStorageDbContext dbContext,
        IStorageManager storage,
        ILogger<DisasterRecoveryService> logger)
    {
        _options = options.Value;
        _dbContext = dbContext;
        _storage = storage;
        _logger = logger;
    }

    public async Task<RebuildReport> RebuildDatabaseFromStorageAsync(CancellationToken ct = default)
    {
        var usersDir = Path.Combine(Path.GetFullPath(_options.BasePath), "users");
        if (!Directory.Exists(usersDir))
        {
            _logger.LogWarning("No users directory found at {UsersDir}", usersDir);
            return new RebuildReport(0, 0, 0, 0);
        }

        int usersProcessed = 0;
        int filesScanned = 0;
        int filesRestored = 0;
        int errorCount = 0;

        foreach (var userFolder in Directory.GetDirectories(usersDir))
        {
            var userEmail = Path.GetFileName(userFolder);
            usersProcessed++;

            var normalizedEmail = userEmail.Trim().ToLowerInvariant();
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            if (user == null)
            {
                user = new UserEntity
                {
                    UserId = $"rec_{Guid.NewGuid():N}",
                    Email = normalizedEmail,
                    DisplayName = userEmail,
                    CreatedAtUtc = now,
                    LastLoginUtc = now
                };
                _dbContext.Users.Add(user);
                await _dbContext.SaveChangesAsync(ct);
            }

            var mediaDir = Path.Combine(userFolder, "media");
            if (!Directory.Exists(mediaDir)) continue;

            foreach (var filePath in Directory.EnumerateFiles(mediaDir, "*.*", SearchOption.AllDirectories))
            {
                if (filePath.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;

                filesScanned++;
                try
                {
                    var fileInfo = new FileInfo(filePath);
                    var fileNameWithoutExt = Path.GetFileNameWithoutExtension(filePath);
                    var ext = fileInfo.Extension.ToLowerInvariant();
                    var contentHash = fileNameWithoutExt;

                    bool exists = await _dbContext.MediaFiles
                        .AnyAsync(m => m.UserId == user.UserId && m.ContentHash == contentHash, ct);

                    if (exists)
                    {
                        continue;
                    }

                    if (contentHash.Length != 16 && contentHash.Length != 64)
                    {
                        await using var fs = File.OpenRead(filePath);
                        var xx = new XxHash64();
                        var buf = new byte[64 * 1024];
                        int r;
                        while ((r = await fs.ReadAsync(buf, ct)) > 0)
                        {
                            xx.Append(buf.AsSpan(0, r));
                        }
                        contentHash = Convert.ToHexString(xx.GetCurrentHash()).ToLowerInvariant();
                    }

                    var mimeType = ext switch
                    {
                        ".jpg" or ".jpeg" => "image/jpeg",
                        ".png" => "image/png",
                        ".webp" => "image/webp",
                        ".mp4" => "video/mp4",
                        ".mov" => "video/quicktime",
                        _ => "application/octet-stream"
                    };

                    int? width = null;
                    int? height = null;
                    long creationDateUtc = new DateTimeOffset(fileInfo.CreationTimeUtc).ToUnixTimeMilliseconds();

                    if (mimeType.StartsWith("image/"))
                    {
                        try
                        {
                            var info = await Image.IdentifyAsync(filePath, ct);
                            if (info != null)
                            {
                                width = info.Width;
                                height = info.Height;
                            }
                        }
                        catch
                        {
                            // Ignore image identify error during recovery
                        }
                    }

                    var relativePath = _storage.GetRelativePath(filePath);
                    var mediaId = Guid.NewGuid().ToString("N");

                    _dbContext.MediaFiles.Add(new MediaEntity
                    {
                        Id = mediaId,
                        UserId = user.UserId,
                        UserEmail = user.Email,
                        ContentHash = contentHash,
                        FileName = fileInfo.Name,
                        MimeType = mimeType,
                        FileSize = fileInfo.Length,
                        CreationDateUtc = creationDateUtc,
                        UploadedDateUtc = now,
                        RelativeStoragePath = relativePath,
                        ThumbnailPath = null,
                        Width = width,
                        Height = height,
                        DurationMs = null,
                        DeviceId = "recovered",
                        OriginalFolderPath = null
                    });

                    await _dbContext.SaveChangesAsync(ct);
                    filesRestored++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to restore file {File}", filePath);
                    errorCount++;
                }
            }
        }

        return new RebuildReport(usersProcessed, filesScanned, filesRestored, errorCount);
    }
}
