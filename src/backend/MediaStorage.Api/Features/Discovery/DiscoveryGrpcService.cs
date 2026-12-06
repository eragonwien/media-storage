using Grpc.Core;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Features.Discovery.GetServerInfo;
using MediaStorage.Api.Features.Discovery.Ping;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Discovery;

public class DiscoveryGrpcService(
    IUserContext userContext,
    IDispatcher dispatcher) : DiscoveryService.DiscoveryServiceBase
{
    public override Task<PingResponse> Ping(PingRequest request, ServerCallContext context)
    {
        return dispatcher.QueryAsync<PingQuery, PingResponse>(new PingQuery(), context.CancellationToken);
    }

    public override Task<ServerInfoResponse> GetServerInfo(ServerInfoRequest request, ServerCallContext context)
    {
        var identity = userContext.GetUserIdentity(context);
        return dispatcher.QueryAsync<GetServerInfoQuery, ServerInfoResponse>(
            new GetServerInfoQuery(identity), context.CancellationToken);
    }
}
