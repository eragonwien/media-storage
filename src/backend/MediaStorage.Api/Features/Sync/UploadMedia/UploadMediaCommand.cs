using Grpc.Core;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Sync.UploadMedia;

public sealed record UploadMediaCommand(UserIdentity Identity, IAsyncStreamReader<UploadMediaChunk> RequestStream)
    : ICommand<UploadMediaSummary>;
