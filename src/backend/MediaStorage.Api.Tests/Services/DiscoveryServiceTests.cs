using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data;
using MediaStorage.Api.Data.Models;
using MediaStorage.Api.Services;
using MediaStorage.Api.Storage;
using MediaStorage.Api.Tests.TestHelpers;
using MediaStorage.Shared.Protos;
using Xunit;

namespace MediaStorage.Api.Tests.Services;

public class DiscoveryServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly DiscoveryServiceImpl _service;
    private readonly FakeUserContext _userContext;
    private readonly MediaRepository _repository;

    public DiscoveryServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "discovery_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var options = Options.Create(new StorageOptions
        {
            BasePath = _tempDir,
            DatabasePath = Path.Combine(_tempDir, "discovery.db")
        });

        var initializer = new DatabaseInitializer(options, NullLogger<DatabaseInitializer>.Instance);
        initializer.InitializeAsync().GetAwaiter().GetResult();

        _userContext = new FakeUserContext();
        _repository = new MediaRepository(options);
        var storage = new StorageManager(options);

        _service = new DiscoveryServiceImpl(
            _userContext,
            _repository,
            storage,
            NullLogger<DiscoveryServiceImpl>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    [Fact]
    public async Task Ping_ReturnsReadyAndServerDetails()
    {
        var response = await _service.Ping(new PingRequest(), new TestServerCallContext());

        Assert.NotNull(response);
        Assert.True(response.IsReady);
        Assert.Equal("MediaStorage.Api", response.ServerName);
        Assert.Equal("1.0.0", response.ServerVersion);
        Assert.True(response.ServerTimestampUtc > 0);
    }

    [Fact]
    public async Task GetServerInfo_ReturnsUserStorageUsage()
    {
        // Insert a media file for current user
        await _repository.InsertMediaAsync(new MediaEntity
        {
            Id = "media_info_1",
            UserId = _userContext.CurrentIdentity.UserId,
            UserEmail = _userContext.CurrentIdentity.Email,
            ContentHash = "hash1",
            FileName = "1.jpg",
            MimeType = "image/jpeg",
            FileSize = 2048,
            CreationDateUtc = 1000,
            UploadedDateUtc = 1000,
            RelativeStoragePath = "path/1.jpg",
            DeviceId = "dev1"
        });

        var response = await _service.GetServerInfo(new ServerInfoRequest(), new TestServerCallContext());

        Assert.NotNull(response);
        Assert.Equal(_userContext.CurrentIdentity.Email, response.AuthenticatedUserEmail);
        Assert.Equal(1, response.UserMediaCount);
        Assert.Equal(2048, response.UserMediaTotalBytes);
        Assert.True(response.StorageTotalBytes > 0);
    }
}
