using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetMediaById;

public static class GetMediaByIdEndpoint
{
    public static RouteGroupBuilder MapGetMediaByIdEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("/media/{id}", async (string id, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var item = await dispatcher.QueryAsync<GetMediaByIdQuery, MediaItemDto?>(
                new GetMediaByIdQuery(id), ct);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        return group;
    }
}
