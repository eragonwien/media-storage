using System.Net.Http.Headers;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using MediaStorage.Shared.Protos;
using Xunit;

namespace MediaStorage.Api.Tests.Integration;

public class ApiEndToEndIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _testStorageDir;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _httpClient;
    private readonly GrpcChannel _channel;

    public ApiEndToEndIntegrationTests(WebApplicationFactory<Program> baseFactory)
    {
        _testStorageDir = Path.Combine(Path.GetTempPath(), "mediastorage_e2e_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testStorageDir);

        _factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Storage:BasePath"] = _testStorageDir,
                    ["Storage:DatabasePath"] = Path.Combine(_testStorageDir, "e2e.db"),
                    ["Auth:AllowTestTokens"] = "true",
                    ["Google:ClientId"] = "e2e-test-client"
                });
            });
        });

        _httpClient = _factory.CreateClient();
        _channel = GrpcChannel.ForAddress(_httpClient.BaseAddress!, new GrpcChannelOptions
        {
            HttpClient = _httpClient
        });
    }

    public void Dispose()
    {
        _channel.Dispose();
        _httpClient.Dispose();
        if (Directory.Exists(_testStorageDir))
        {
            try { Directory.Delete(_testStorageDir, true); } catch { }
        }
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthyStatus()
    {
        var response = await _httpClient.GetAsync("/health");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("healthy", content);
    }

    [Fact]
    public async Task EndToEnd_Discovery_Sync_Upload_And_Feed()
    {
        var discoveryClient = new DiscoveryService.DiscoveryServiceClient(_channel);
        var syncClient = new SyncService.SyncServiceClient(_channel);
        var mediaClient = new MediaService.MediaServiceClient(_channel);

        // 1. Unauthenticated Ping
        var ping = await discoveryClient.PingAsync(new PingRequest { ClientId = "e2e_client" });
        Assert.True(ping.IsReady);
        Assert.Equal("MediaStorage.Api", ping.ServerName);

        // Set up auth metadata for Alice
        var authMetadata = new Metadata
        {
            { "Authorization", "Bearer test:alice_sub_123:alice@test.com:Alice Smith" }
        };

        // 2. Authenticated Server Info
        var serverInfo = await discoveryClient.GetServerInfoAsync(new ServerInfoRequest(), authMetadata);
        Assert.Equal("alice@test.com", serverInfo.AuthenticatedUserEmail);

        // 3. Check Candidates
        var testHash = "e2e_hash_1122334455667788";
        var candidateReq = new CheckCandidatesRequest
        {
            DeviceId = "device_e2e_1",
            Candidates =
            {
                new CandidateItem
                {
                    ClientItemId = "local_item_1",
                    ContentHash = testHash,
                    FileName = "sample.jpg",
                    FileSize = 10,
                    CreationDateUtc = 1700000000000
                }
            }
        };

        var checkRes = await syncClient.CheckCandidatesAsync(candidateReq, authMetadata);
        Assert.Single(checkRes.Results);
        Assert.False(checkRes.Results[0].AlreadyExists);

        // 4. Stream Upload File
        using var uploadCall = syncClient.UploadMedia(authMetadata);
        await uploadCall.RequestStream.WriteAsync(new UploadMediaChunk
        {
            Metadata = new UploadMediaMetadata
            {
                ClientItemId = "local_item_1",
                DeviceId = "device_e2e_1",
                ContentHash = testHash,
                FileName = "sample.jpg",
                MimeType = "image/jpeg",
                FileSize = 10,
                CreationDateUtc = 1700000000000,
                OriginalFolder = "DCIM/Camera"
            }
        });

        await uploadCall.RequestStream.WriteAsync(new UploadMediaChunk
        {
            Chunk = ByteString.CopyFrom(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })
        });
        await uploadCall.RequestStream.CompleteAsync();

        var uploadSummary = await uploadCall;
        Assert.True(uploadSummary.Success);
        Assert.Equal(10, uploadSummary.BytesWritten);
        Assert.False(string.IsNullOrEmpty(uploadSummary.MediaId));

        // 5. Query Media Feed
        var feed = await mediaClient.GetMediaFeedAsync(new MediaFeedRequest { PageSize = 10 }, authMetadata);
        Assert.Single(feed.Items);
        Assert.Equal(testHash, feed.Items[0].ContentHash);
        Assert.Equal("sample.jpg", feed.Items[0].FileName);
        Assert.Equal(10, feed.Items[0].FileSize);
        Assert.Equal(1700000000000, feed.Items[0].CreationDateUtc);

        // 6. Check Candidates again - must now show AlreadyExists = true
        var checkAgain = await syncClient.CheckCandidatesAsync(candidateReq, authMetadata);
        Assert.Single(checkAgain.Results);
        Assert.True(checkAgain.Results[0].AlreadyExists);
        Assert.Equal(uploadSummary.MediaId, checkAgain.Results[0].ExistingMediaId);
    }
}
