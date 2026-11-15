using System.IO.Hashing;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data;
using MediaStorage.Api.Data.Models;
using MediaStorage.Api.Storage;
using SixLabors.ImageSharp;

namespace MediaStorage.Api.Recovery;

public class DisasterRecoveryService : IDisasterRecoveryService
{
    private readonly StorageOptions _options;
    private readonly IMediaRepository _repository;
    private readonly IStorageManager _storage;
    private readonly ILogger<DisasterRecoveryService> _logger;

    public DisasterRecoveryService(
        IOptions<StorageOptions> options,
        IMediaRepository repository,
        IStorageManager storage,
        ILogger<DisasterRecoveryService> logger)
    {
        _options = options.Value;
        _repository = repository;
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

            // Ensure user exists in database
            var user = await _repository.GetUserByEmailAsync(userEmail, ct);
            if (user == null)
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                user = new UserEntity
                {
                    UserId = $"rec_{Guid.NewGuid():N}",
                    Email = userEmail,
                    DisplayName = userEmail,
                    CreatedAtUtc = now,
                    LastLoginUtc = now
                };
                await _repository.UpsertUserAsync(user, ct);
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

                    // Verify if media already exists in SQLite
                    bool exists = await _repository.MediaExistsByHashAsync(user.UserId, contentHash, ct);
                    if (exists)
                    {
                        continue;
                    }

                    // Compute hash if file name is not hex hash format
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

                    await _repository.InsertMediaAsync(new MediaEntity
                    {
                        Id = mediaId,
                        UserId = user.UserId,
                        UserEmail = user.Email,
                        ContentHash = contentHash,
                        FileName = fileInfo.Name,
                        MimeType = mimeType,
                        FileSize = fileInfo.Length,
                        CreationDateUtc = creationDateUtc,
                        UploadedDateUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        RelativeStoragePath = relativePath,
                        ThumbnailPath = null,
                        Width = width,
                        Height = height,
                        DurationMs = null,
                        DeviceId = "recovered",
                        OriginalFolderPath = null
                    }, ct);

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
