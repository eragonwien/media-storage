using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data;
using MediaStorage.Api.Data.Models;
using MediaStorage.Api.Imaging;
using MediaStorage.Api.Services;
using MediaStorage.Api.Storage;
using MediaStorage.Api.Tests.TestHelpers;
using MediaStorage.Shared.Protos;
using Xunit;

namespace MediaStorage.Api.Tests.Services;

public class MediaServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly MediaServiceImpl _service;
    private readonly FakeUserContext _userContext;
    private readonly MediaRepository _repository;
    private readonly StorageManager _storage;

    public MediaServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "mediasvc_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var options = Options.Create(new StorageOptions
        {
            BasePath = _tempDir,
            DatabasePath = Path.Combine(_tempDir, "media.db")
        });

        var initializer = new DatabaseInitializer(options, NullLogger<DatabaseInitializer>.Instance);
        initializer.InitializeAsync().GetAwaiter().GetResult();

        _userContext = new FakeUserContext
        {
            CurrentIdentity = new("user_alice_id", "alice@example.com", "Alice", null)
        };
        _repository = new MediaRepository(options);
        _storage = new StorageManager(options);
        var thumbnailService = new ThumbnailService(_storage, NullLogger<ThumbnailService>.Instance);

        _service = new MediaServiceImpl(
            _userContext,
            _repository,
            _storage,
            thumbnailService,
            NullLogger<MediaServiceImpl>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    [Fact]
    public async Task GetMediaFeed_ReturnsCreationDateOrderedItemsAndCursor()
    {
        var aliceId = _userContext.CurrentIdentity.UserId;
        var aliceEmail = _userContext.CurrentIdentity.Email;

        // Insert items out of chronological order
        var timestamps = new[] { 1000L, 5000L, 2000L, 4000L };
        for (int i = 0; i < timestamps.Length; i++)
        {
            await _repository.InsertMediaAsync(new MediaEntity
            {
                Id = $"item_{i}",
                UserId = aliceId,
                UserEmail = aliceEmail,
                ContentHash = $"hash_{i}",
                FileName = $"photo_{i}.jpg",
                MimeType = "image/jpeg",
                FileSize = 100,
                CreationDateUtc = timestamps[i],
                UploadedDateUtc = 9999999, // Upload date should not dictate feed order
                RelativeStoragePath = $"path/{i}.jpg",
                DeviceId = "dev1"
            });
        }

        // Request page 1 with page_size = 2
        var feed1 = await _service.GetMediaFeed(new MediaFeedRequest { PageSize = 2 }, new TestServerCallContext());

        Assert.Equal(2, feed1.Items.Count);
        Assert.True(feed1.HasMore);
        Assert.Equal(5000L, feed1.Items[0].CreationDateUtc);
        Assert.Equal(4000L, feed1.Items[1].CreationDateUtc);
        Assert.Equal("4000", feed1.NextCursor);

        // Request page 2 using cursor
        var feed2 = await _service.GetMediaFeed(new MediaFeedRequest { PageSize = 2, Cursor = feed1.NextCursor }, new TestServerCallContext());

        Assert.Equal(2, feed2.Items.Count);
        Assert.False(feed2.HasMore);
        Assert.Equal(2000L, feed2.Items[0].CreationDateUtc);
        Assert.Equal(1000L, feed2.Items[1].CreationDateUtc);
    }

    [Fact]
    public async Task GetMediaDownload_StreamsEntireFileSuccessfully()
    {
        var aliceId = _userContext.CurrentIdentity.UserId;
        var aliceEmail = _userContext.CurrentIdentity.Email;

        // Create actual physical file on disk
        var filePath = _storage.ResolveUserMediaPath(aliceEmail, 1700000000000, "11223344", "test.bin");
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        var expectedBytes = new byte[128 * 1024]; // 128 KB
        Random.Shared.NextBytes(expectedBytes);
        await File.WriteAllBytesAsync(filePath, expectedBytes);

        var mediaId = "media_download_test";
        await _repository.InsertMediaAsync(new MediaEntity
        {
            Id = mediaId,
            UserId = aliceId,
            UserEmail = aliceEmail,
            ContentHash = "11223344",
            FileName = "test.bin",
            MimeType = "application/octet-stream",
            FileSize = expectedBytes.Length,
            CreationDateUtc = 1700000000000,
            UploadedDateUtc = 1700000000000,
            RelativeStoragePath = _storage.GetRelativePath(filePath),
            DeviceId = "dev1"
        });

        var writer = new TestServerStreamWriter<MediaDownloadChunk>();
        await _service.GetMediaDownload(new MediaDownloadRequest { MediaId = mediaId }, writer, new TestServerCallContext());

        var receivedBytes = writer.WrittenItems.SelectMany(c => c.Data.ToByteArray()).ToArray();
        Assert.Equal(expectedBytes.Length, receivedBytes.Length);
        Assert.Equal(expectedBytes, receivedBytes);
    }

    [Fact]
    public async Task CrossUserAccess_DeniedWithNotFound()
    {
        // Insert media belonging to Alice
        await _repository.InsertMediaAsync(new MediaEntity
        {
            Id = "alices_private_photo",
            UserId = "user_alice_id",
            UserEmail = "alice@example.com",
            ContentHash = "alice_hash",
            FileName = "private.jpg",
            MimeType = "image/jpeg",
            FileSize = 50,
            CreationDateUtc = 1000,
            UploadedDateUtc = 1000,
            RelativeStoragePath = "path/private.jpg",
            DeviceId = "dev1"
        });

        // Switch authenticated identity to Bob
        _userContext.CurrentIdentity = new("user_bob_id", "bob@example.com", "Bob", null);

        // Bob requests Alice's media details
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.GetMediaDetails(new MediaDetailsRequest { MediaId = "alices_private_photo" }, new TestServerCallContext()));

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
    }
}
