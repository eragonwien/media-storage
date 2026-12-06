using MediaStorage.Api.Common.Updates;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Updates.CheckForUpdates;

public static class CheckForUpdatesEndpoint
{
    public static RouteGroupBuilder MapCheckForUpdatesEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("/check", async (IDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync<CheckForUpdatesQuery, UpdateCheckResult>(
                new CheckForUpdatesQuery(), ct);
            return Results.Ok(result);
        });

        return group;
    }
}
