using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Discovery.GetServerInfo;

public sealed class GetServerInfoHandler(
    IDiscoveryRepository repository,
    IStorageManager storage) : IQueryHandler<GetServerInfoQuery, ServerInfoResponse>
{
    public async Task<ServerInfoResponse> HandleAsync(GetServerInfoQuery query, CancellationToken ct = default)
    {
        var (totalStorage, freeStorage) = storage.GetStorageCapacity();
        var (userFiles, userBytes) = await repository.GetUserStorageStatsAsync(query.Identity.UserId, ct);

        return new ServerInfoResponse
        {
            ServerId = Environment.MachineName,
            AuthenticatedUserEmail = query.Identity.Email,
            StorageTotalBytes = totalStorage,
            StorageFreeBytes = freeStorage,
            UserMediaCount = userFiles,
            UserMediaTotalBytes = userBytes
        };
    }
}
