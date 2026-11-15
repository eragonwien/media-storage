using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data;
using MediaStorage.Api.Recovery;
using MediaStorage.Api.Storage;
using Xunit;

namespace MediaStorage.Api.Tests.Recovery;

public class DisasterRecoveryServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly StorageOptions _options;
    private readonly StorageManager _storage;
    private readonly MediaRepository _repository;
    private readonly DisasterRecoveryService _recovery;

    public DisasterRecoveryServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "recovery_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        _options = new StorageOptions
        {
            BasePath = _tempDir,
            DatabasePath = Path.Combine(_tempDir, "recovery.db")
        };

        var optionsWrapper = Options.Create(_options);
        var initializer = new DatabaseInitializer(optionsWrapper, NullLogger<DatabaseInitializer>.Instance);
        initializer.InitializeAsync().GetAwaiter().GetResult();

        _storage = new StorageManager(optionsWrapper);
        _repository = new MediaRepository(optionsWrapper);
        _recovery = new DisasterRecoveryService(
            optionsWrapper,
            _repository,
            _storage,
            NullLogger<DisasterRecoveryService>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    [Fact]
    public async Task RebuildDatabaseFromStorage_RestoresAllUsersAndMediaFilesFromDisk()
    {
        // 1. Manually create file structure on disk representing two users
        var aliceFile1 = Path.Combine(_tempDir, "users", "alice@example.com", "media", "2026", "11", "a1", "a1f8b3c99021e84d.jpg");
        var aliceFile2 = Path.Combine(_tempDir, "users", "alice@example.com", "media", "2026", "11", "5e", "5e092dca38914ba2.mp4");
        var bobFile1 = Path.Combine(_tempDir, "users", "bob@example.com", "media", "2025", "08", "c4", "c4930d81e9f1a23b.jpg");

        Directory.CreateDirectory(Path.GetDirectoryName(aliceFile1)!);
        Directory.CreateDirectory(Path.GetDirectoryName(aliceFile2)!);
        Directory.CreateDirectory(Path.GetDirectoryName(bobFile1)!);

        await File.WriteAllBytesAsync(aliceFile1, new byte[] { 1, 2, 3 });
        await File.WriteAllBytesAsync(aliceFile2, new byte[] { 4, 5, 6, 7 });
        await File.WriteAllBytesAsync(bobFile1, new byte[] { 8, 9 });

        // 2. Run rebuild on an empty database
        var report = await _recovery.RebuildDatabaseFromStorageAsync();

        Assert.Equal(2, report.UsersProcessed);
        Assert.Equal(3, report.FilesScanned);
        Assert.Equal(3, report.FilesRestored);
        Assert.Equal(0, report.Errors);

        // 3. Verify users exist
        var aliceUser = await _repository.GetUserByEmailAsync("alice@example.com");
        var bobUser = await _repository.GetUserByEmailAsync("bob@example.com");
        Assert.NotNull(aliceUser);
        Assert.NotNull(bobUser);

        // 4. Verify media files restored for Alice
        var aliceFeed = await _repository.GetMediaFeedAsync(aliceUser.UserId, 10, null, null);
        Assert.Equal(2, aliceFeed.Count);
        Assert.Contains(aliceFeed, m => m.ContentHash == "a1f8b3c99021e84d" && m.MimeType == "image/jpeg");
        Assert.Contains(aliceFeed, m => m.ContentHash == "5e092dca38914ba2" && m.MimeType == "video/mp4");

        // 5. Verify media files restored for Bob
        var bobFeed = await _repository.GetMediaFeedAsync(bobUser.UserId, 10, null, null);
        Assert.Single(bobFeed);
        Assert.Equal("c4930d81e9f1a23b", bobFeed[0].ContentHash);

        // 6. Running rebuild again should scan 3 files and restore 0 (idempotent deduplication)
        var idempotentReport = await _recovery.RebuildDatabaseFromStorageAsync();
        Assert.Equal(3, idempotentReport.FilesScanned);
        Assert.Equal(0, idempotentReport.FilesRestored);
    }
}
