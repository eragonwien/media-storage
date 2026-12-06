using MediaStorage.Api.Features.Admin.GetCurrentUser;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetUsers;

public static class GetUsersEndpoint
{
    public static RouteGroupBuilder MapGetUsersEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("/users", async (HttpContext ctx, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var currentUser = await dispatcher.QueryAsync<GetCurrentUserQuery, CurrentUserDto>(
                new GetCurrentUserQuery(ctx.User), ct);
            if (!currentUser.IsAdmin)
            {
                return Results.Ok(new List<UserSummaryDto>());
            }

            var result = await dispatcher.QueryAsync<GetUsersQuery, List<UserSummaryDto>>(
                new GetUsersQuery(), ct);
            return Results.Ok(result);
        });

        return group;
    }
}
