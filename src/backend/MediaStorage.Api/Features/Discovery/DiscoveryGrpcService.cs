using Grpc.Core;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Discovery;

public class DiscoveryGrpcService : DiscoveryService.DiscoveryServiceBase
{
    private readonly IUserContext _userContext;
    private readonly IDiscoveryRepository _repository;
    private readonly IStorageManager _storage;
    private readonly ILogger<DiscoveryGrpcService> _logger;

    public DiscoveryGrpcService(
        IUserContext userContext,
        IDiscoveryRepository repository,
        IStorageManager storage,
        ILogger<DiscoveryGrpcService> logger)
    {
        _userContext = userContext;
        _repository = repository;
        _storage = storage;
        _logger = logger;
    }

    public override Task<PingResponse> Ping(PingRequest request, ServerCallContext context)
    {
        return Task.FromResult(new PingResponse
        {
            ServerName = "MediaStorage.Api",
            ServerVersion = "1.0.0",
            ServerTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            IsReady = true
        });
    }

    public override async Task<ServerInfoResponse> GetServerInfo(ServerInfoRequest request, ServerCallContext context)
    {
        var identity = _userContext.GetUserIdentity(context);
        var (totalStorage, freeStorage) = _storage.GetStorageCapacity();
        var (userFiles, userBytes) = await _repository.GetUserStorageStatsAsync(identity.UserId, context.CancellationToken);

        return new ServerInfoResponse
        {
            ServerId = Environment.MachineName,
            AuthenticatedUserEmail = identity.Email,
            StorageTotalBytes = totalStorage,
            StorageFreeBytes = freeStorage,
            UserMediaCount = userFiles,
            UserMediaTotalBytes = userBytes
        };
    }
}
