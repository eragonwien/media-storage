using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetMediaDownload;

public static class GetMediaDownloadEndpoint
{
    public static RouteGroupBuilder MapGetMediaDownloadEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/download/{id}", async (string id, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync<GetMediaDownloadQuery, GetMediaDownloadResponse?>(
                new GetMediaDownloadQuery(id), ct);

            return result is null
                ? Results.NotFound("Media not found")
                : Results.File(result.FilePath, result.MimeType, result.FileName, enableRangeProcessing: true);
        });

        group.MapGet("/stream/{id}", async (string id, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync<GetMediaDownloadQuery, GetMediaDownloadResponse?>(
                new GetMediaDownloadQuery(id), ct);

            return result is null
                ? Results.NotFound("Media not found")
                : Results.File(result.FilePath, result.MimeType, enableRangeProcessing: true);
        });

        return group;
    }
}
