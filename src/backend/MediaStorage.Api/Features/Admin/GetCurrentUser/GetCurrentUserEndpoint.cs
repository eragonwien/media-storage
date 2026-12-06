using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetCurrentUser;

public static class GetCurrentUserEndpoint
{
    public static RouteGroupBuilder MapGetCurrentUserEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("/me", async (HttpContext ctx, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync<GetCurrentUserQuery, CurrentUserDto>(
                new GetCurrentUserQuery(ctx.User), ct);
            return Results.Ok(result);
        });

        return group;
    }
}
