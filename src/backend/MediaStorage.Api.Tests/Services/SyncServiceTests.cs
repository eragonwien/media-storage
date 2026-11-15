using Google.Protobuf;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data;
using MediaStorage.Api.Imaging;
using MediaStorage.Api.Services;
using MediaStorage.Api.Storage;
using MediaStorage.Api.Tests.TestHelpers;
using MediaStorage.Shared.Protos;
using Xunit;

namespace MediaStorage.Api.Tests.Services;

public class SyncServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly SyncServiceImpl _service;
    private readonly FakeUserContext _userContext;
    private readonly MediaRepository _repository;
    private readonly StorageManager _storage;

    public SyncServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "sync_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var options = Options.Create(new StorageOptions
        {
            BasePath = _tempDir,
            DatabasePath = Path.Combine(_tempDir, "sync.db")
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

        _service = new SyncServiceImpl(
            _userContext,
            _repository,
            _storage,
            thumbnailService,
            NullLogger<SyncServiceImpl>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    [Fact]
    public async Task CheckCandidates_DetectsExistingAndNovelFiles()
    {
        var hashExisting = "1111222233334444";
        var hashNovel = "aaaabbbbccccdddd";

        // Upload first file
        var meta = new UploadMediaMetadata
        {
            ClientItemId = "local_1",
            DeviceId = "phone_pixel",
            ContentHash = hashExisting,
            FileName = "existing.jpg",
            MimeType = "image/jpeg",
            FileSize = 5,
            CreationDateUtc = 1700000000000,
            OriginalFolder = "DCIM/Camera"
        };

        var chunks = new[]
        {
            new UploadMediaChunk { Metadata = meta },
            new UploadMediaChunk { Chunk = ByteString.CopyFrom(new byte[] { 1, 2, 3, 4, 5 }) }
        };

        var uploadSummary = await _service.UploadMedia(new TestAsyncStreamReader<UploadMediaChunk>(chunks), new TestServerCallContext());
        Assert.True(uploadSummary.Success);

        // Now run CheckCandidates
        var checkReq = new CheckCandidatesRequest
        {
            DeviceId = "phone_pixel",
            Candidates =
            {
                new CandidateItem { ClientItemId = "local_1", ContentHash = hashExisting, FileName = "existing.jpg" },
                new CandidateItem { ClientItemId = "local_2", ContentHash = hashNovel, FileName = "novel.jpg" }
            }
        };

        var checkRes = await _service.CheckCandidates(checkReq, new TestServerCallContext());

        Assert.Equal(2, checkRes.Results.Count);

        var result1 = checkRes.Results.First(r => r.ContentHash == hashExisting);
        Assert.True(result1.AlreadyExists);
        Assert.Equal(uploadSummary.MediaId, result1.ExistingMediaId);

        var result2 = checkRes.Results.First(r => r.ContentHash == hashNovel);
        Assert.False(result2.AlreadyExists);
        Assert.Empty(result2.ExistingMediaId);
    }

    [Fact]
    public async Task UploadMedia_SavesFileDirectlyUnderUserDirectory()
    {
        var contentHash = "aabbccddeeff0011";
        var creationDate = new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

        var meta = new UploadMediaMetadata
        {
            ClientItemId = "item_123",
            DeviceId = "phone_samsung",
            ContentHash = contentHash,
            FileName = "vacation.jpg",
            MimeType = "image/jpeg",
            FileSize = 10,
            CreationDateUtc = creationDate,
            OriginalFolder = "Pictures/Vacation"
        };

        var payload = new byte[] { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 };
        var chunks = new[]
        {
            new UploadMediaChunk { Metadata = meta },
            new UploadMediaChunk { Chunk = ByteString.CopyFrom(payload) }
        };

        var summary = await _service.UploadMedia(new TestAsyncStreamReader<UploadMediaChunk>(chunks), new TestServerCallContext());

        Assert.True(summary.Success);
        Assert.Equal(10, summary.BytesWritten);
        Assert.False(string.IsNullOrEmpty(summary.MediaId));

        // Verify physical file was written under users/alice@example.com/media/2026/11/aa/aabbccddeeff0011.jpg
        var expectedPath = _storage.ResolveUserMediaPath("alice@example.com", creationDate, contentHash, "vacation.jpg");
        Assert.True(File.Exists(expectedPath));
        Assert.Equal(10, new FileInfo(expectedPath).Length);

        // Verify database entry
        var dbRecord = await _repository.GetMediaByIdAsync(summary.MediaId, _userContext.CurrentIdentity.UserId);
        Assert.NotNull(dbRecord);
        Assert.Equal("alice@example.com", dbRecord.UserEmail);
        Assert.Equal(contentHash, dbRecord.ContentHash);
        Assert.Equal(10, dbRecord.FileSize);
        Assert.Equal("Pictures/Vacation", dbRecord.OriginalFolderPath);
    }

    [Fact]
    public async Task UploadMedia_DuplicateContentHashSkipsReUpload()
    {
        var contentHash = "9988776655443322";
        var meta = new UploadMediaMetadata
        {
            ClientItemId = "item_dup",
            DeviceId = "phone_pixel",
            ContentHash = contentHash,
            FileName = "dup.jpg",
            MimeType = "image/jpeg",
            FileSize = 3,
            CreationDateUtc = 1700000000000
        };

        var chunks1 = new[]
        {
            new UploadMediaChunk { Metadata = meta },
            new UploadMediaChunk { Chunk = ByteString.CopyFrom(new byte[] { 1, 2, 3 }) }
        };

        var firstUpload = await _service.UploadMedia(new TestAsyncStreamReader<UploadMediaChunk>(chunks1), new TestServerCallContext());
        Assert.True(firstUpload.Success);
        Assert.Equal(3, firstUpload.BytesWritten);

        // Attempt second upload of identical hash
        var chunks2 = new[]
        {
            new UploadMediaChunk { Metadata = meta },
            new UploadMediaChunk { Chunk = ByteString.CopyFrom(new byte[] { 1, 2, 3 }) }
        };

        var secondUpload = await _service.UploadMedia(new TestAsyncStreamReader<UploadMediaChunk>(chunks2), new TestServerCallContext());
        Assert.True(secondUpload.Success);
        Assert.Equal(firstUpload.MediaId, secondUpload.MediaId);
        Assert.Equal(0, secondUpload.BytesWritten); // Skipped re-writing to disk
    }
}
