using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Discovery.Ping;

public sealed class PingHandler : IQueryHandler<PingQuery, PingResponse>
{
    public Task<PingResponse> HandleAsync(PingQuery query, CancellationToken ct = default)
    {
        return Task.FromResult(new PingResponse
        {
            ServerName = "MediaStorage.Api",
            ServerVersion = "1.0.0",
            ServerTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            IsReady = true
        });
    }
}
