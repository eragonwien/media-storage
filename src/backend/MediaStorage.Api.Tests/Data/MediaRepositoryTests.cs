using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data;
using MediaStorage.Api.Data.Models;
using Xunit;

namespace MediaStorage.Api.Tests.Data;

public class MediaRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly MediaRepository _repository;
    private readonly DatabaseInitializer _initializer;

    public MediaRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "mediadb_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var options = Options.Create(new StorageOptions
        {
            BasePath = _tempDir,
            DatabasePath = Path.Combine(_tempDir, "test_repo.db")
        });

        _initializer = new DatabaseInitializer(options, NullLogger<DatabaseInitializer>.Instance);
        _repository = new MediaRepository(options);

        _initializer.InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    [Fact]
    public async Task UpsertUser_InsertsAndUpdatesUserSuccessfully()
    {
        var user = new UserEntity
        {
            UserId = "google_user_1",
            Email = "UserOne@Gmail.com",
            DisplayName = "User One",
            CreatedAtUtc = 1000,
            LastLoginUtc = 1000
        };

        await _repository.UpsertUserAsync(user);

        var fetched = await _repository.GetUserByIdAsync("google_user_1");
        Assert.NotNull(fetched);
        Assert.Equal("userone@gmail.com", fetched.Email);
        Assert.Equal("User One", fetched.DisplayName);

        // Update login timestamp
        user.LastLoginUtc = 2000;
        await _repository.UpsertUserAsync(user);

        var updated = await _repository.GetUserByIdAsync("google_user_1");
        Assert.NotNull(updated);
        Assert.Equal(2000, updated.LastLoginUtc);
    }

    [Fact]
    public async Task GetExistingHashesForUser_ReturnsOnlyExistingHashesForThisUser()
    {
        var userA = "user_a";
        var userB = "user_b";
        var hash1 = "hash_1111111111111111";
        var hash2 = "hash_2222222222222222";
        var hash3 = "hash_3333333333333333";

        // Insert media for user A
        await _repository.InsertMediaAsync(new MediaEntity
        {
            Id = "media_1",
            UserId = userA,
            UserEmail = "a@test.com",
            ContentHash = hash1,
            FileName = "1.jpg",
            MimeType = "image/jpeg",
            FileSize = 100,
            CreationDateUtc = 1000,
            UploadedDateUtc = 1000,
            RelativeStoragePath = "path/1.jpg",
            DeviceId = "dev1"
        });

        // Insert media for user B
        await _repository.InsertMediaAsync(new MediaEntity
        {
            Id = "media_2",
            UserId = userB,
            UserEmail = "b@test.com",
            ContentHash = hash2,
            FileName = "2.jpg",
            MimeType = "image/jpeg",
            FileSize = 200,
            CreationDateUtc = 2000,
            UploadedDateUtc = 2000,
            RelativeStoragePath = "path/2.jpg",
            DeviceId = "dev2"
        });

        // Query user A with hashes 1, 2, and 3
        var existingForA = await _repository.GetExistingHashesForUserAsync(userA, new[] { hash1, hash2, hash3 });

        Assert.Single(existingForA);
        Assert.True(existingForA.ContainsKey(hash1));
        Assert.Equal("media_1", existingForA[hash1]);
        Assert.False(existingForA.ContainsKey(hash2)); // user B's hash must not appear for user A
        Assert.False(existingForA.ContainsKey(hash3));
    }

    [Fact]
    public async Task MultiTenancy_SameHashCanBeOwnedByDifferentUsersWithoutConflict()
    {
        var sharedHash = "identical_hash_123456";

        var mediaA = new MediaEntity
        {
            Id = "media_alice",
            UserId = "user_alice",
            UserEmail = "alice@test.com",
            ContentHash = sharedHash,
            FileName = "pic.jpg",
            MimeType = "image/jpeg",
            FileSize = 500,
            CreationDateUtc = 1000,
            UploadedDateUtc = 1000,
            RelativeStoragePath = "users/alice@test.com/media/pic.jpg",
            DeviceId = "dev1"
        };

        var mediaB = new MediaEntity
        {
            Id = "media_bob",
            UserId = "user_bob",
            UserEmail = "bob@test.com",
            ContentHash = sharedHash,
            FileName = "pic.jpg",
            MimeType = "image/jpeg",
            FileSize = 500,
            CreationDateUtc = 1000,
            UploadedDateUtc = 1000,
            RelativeStoragePath = "users/bob@test.com/media/pic.jpg",
            DeviceId = "dev2"
        };

        await _repository.InsertMediaAsync(mediaA);
        await _repository.InsertMediaAsync(mediaB);

        var fetchedA = await _repository.GetMediaByIdAsync("media_alice", "user_alice");
        var fetchedB = await _repository.GetMediaByIdAsync("media_bob", "user_bob");

        Assert.NotNull(fetchedA);
        Assert.NotNull(fetchedB);
        Assert.Equal(sharedHash, fetchedA.ContentHash);
        Assert.Equal(sharedHash, fetchedB.ContentHash);

        // Cross-access must return null
        var crossAccess = await _repository.GetMediaByIdAsync("media_alice", "user_bob");
        Assert.Null(crossAccess);
    }

    [Fact]
    public async Task GetMediaFeed_SortsByCreationDateDescendingAndSupportsPagination()
    {
        var userId = "user_feed_test";

        // Insert 5 media files with varying creation dates (not in chronological order of upload)
        var dates = new[] { 1000L, 5000L, 2000L, 4000L, 3000L };
        for (int i = 0; i < dates.Length; i++)
        {
            await _repository.InsertMediaAsync(new MediaEntity
            {
                Id = $"item_{i}",
                UserId = userId,
                UserEmail = "feed@test.com",
                ContentHash = $"hash_{i}",
                FileName = $"photo_{i}.jpg",
                MimeType = "image/jpeg",
                FileSize = 1024,
                CreationDateUtc = dates[i],
                UploadedDateUtc = 999999, // Upload date is ignored in sorting
                RelativeStoragePath = $"path/{i}.jpg",
                DeviceId = "dev1"
            });
        }

        // Fetch page 1 (size 3)
        var page1 = await _repository.GetMediaFeedAsync(userId, pageSize: 3, beforeTimestampUtc: null, filterMimePrefix: null);
        Assert.Equal(3, page1.Count);
        Assert.Equal(5000L, page1[0].CreationDateUtc);
        Assert.Equal(4000L, page1[1].CreationDateUtc);
        Assert.Equal(3000L, page1[2].CreationDateUtc);

        // Fetch page 2 (before 3000)
        var page2 = await _repository.GetMediaFeedAsync(userId, pageSize: 3, beforeTimestampUtc: 3000L, filterMimePrefix: null);
        Assert.Equal(2, page2.Count);
        Assert.Equal(2000L, page2[0].CreationDateUtc);
        Assert.Equal(1000L, page2[1].CreationDateUtc);
    }
}
