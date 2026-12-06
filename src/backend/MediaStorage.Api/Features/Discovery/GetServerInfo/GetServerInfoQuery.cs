using MediaStorage.Api.Common.Auth;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Discovery.GetServerInfo;

public sealed record GetServerInfoQuery(UserIdentity Identity) : IQuery<ServerInfoResponse>;
