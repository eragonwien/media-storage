using MediaStorage.Api.Common.Auth;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Sync.CheckCandidates;

public sealed record CheckCandidatesCommand(UserIdentity Identity, CheckCandidatesRequest Request)
    : ICommand<CheckCandidatesResponse>;
