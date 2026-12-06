using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Discovery.Ping;

public sealed record PingQuery : IQuery<PingResponse>;
