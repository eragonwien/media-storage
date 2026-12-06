using MediaStorage.Api.Features.Admin.GetCurrentUser;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetMediaFeed;

public static class GetMediaFeedEndpoint
{
    public static RouteGroupBuilder MapGetMediaFeedEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("/media", async (
            HttpContext ctx,
            string? userEmail,
            int? page,
            int? pageSize,
            string? filterType,
            string? searchQuery,
            IDispatcher dispatcher,
            CancellationToken ct) =>
        {
            var currentUser = await dispatcher.QueryAsync<GetCurrentUserQuery, CurrentUserDto>(
                new GetCurrentUserQuery(ctx.User), ct);

            var effectiveEmail = currentUser.IsAdmin ? userEmail : currentUser.Email;

            var result = await dispatcher.QueryAsync<GetMediaFeedQuery, List<MediaItemDto>>(
                new GetMediaFeedQuery(
                    effectiveEmail,
                    page ?? 1,
                    Math.Clamp(pageSize ?? 200, 1, 500),
                    filterType,
                    searchQuery),
                ct);
            return Results.Ok(result);
        });

        return group;
    }
}
