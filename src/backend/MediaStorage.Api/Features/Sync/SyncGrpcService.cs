using Grpc.Core;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Features.Sync.CheckCandidates;
using MediaStorage.Api.Features.Sync.UploadMedia;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Sync;

public class SyncGrpcService(
    IUserContext userContext,
    IDispatcher dispatcher) : SyncService.SyncServiceBase
{
    public override Task<CheckCandidatesResponse> CheckCandidates(CheckCandidatesRequest request, ServerCallContext context)
    {
        var identity = userContext.GetUserIdentity(context);
        return dispatcher.SendAsync<CheckCandidatesCommand, CheckCandidatesResponse>(
            new CheckCandidatesCommand(identity, request), context.CancellationToken);
    }

    public override Task<UploadMediaSummary> UploadMedia(IAsyncStreamReader<UploadMediaChunk> requestStream, ServerCallContext context)
    {
        var identity = userContext.GetUserIdentity(context);
        return dispatcher.SendAsync<UploadMediaCommand, UploadMediaSummary>(
            new UploadMediaCommand(identity, requestStream), context.CancellationToken);
    }
}
