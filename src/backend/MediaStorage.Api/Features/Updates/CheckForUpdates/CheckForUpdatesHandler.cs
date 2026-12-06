using MediaStorage.Api.Common.Updates;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Updates.CheckForUpdates;

public sealed class CheckForUpdatesHandler(
    IVelopackUpdateService updateService) : IQueryHandler<CheckForUpdatesQuery, UpdateCheckResult>
{
    public Task<UpdateCheckResult> HandleAsync(CheckForUpdatesQuery query, CancellationToken ct = default)
    {
        return updateService.CheckForUpdatesAsync(ct);
    }
}
