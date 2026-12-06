using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetDashboardStats;

public static class GetDashboardStatsEndpoint
{
    public static RouteGroupBuilder MapGetDashboardStatsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("/stats", async (IDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync<GetDashboardStatsQuery, DashboardStatsDto>(
                new GetDashboardStatsQuery(), ct);
            return Results.Ok(result);
        });

        return group;
    }
}
