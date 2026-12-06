using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetThumbnail;

public static class GetThumbnailEndpoint
{
    public static RouteGroupBuilder MapGetThumbnailEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("/thumbnail/{id}", async (
            string id,
            int? size,
            IDispatcher dispatcher,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync<GetThumbnailQuery, GetThumbnailResponse?>(
                new GetThumbnailQuery(id, size ?? 256), ct);

            return result is null
                ? Results.NotFound()
                : Results.File(result.FilePath, "image/webp");
        });

        return group;
    }
}
