using MediaStorage.Api.Features.Media.GetMediaDownload;
using MediaStorage.Api.Features.Media.GetThumbnail;

namespace MediaStorage.Api.Features.Media;

public static class MediaEndpoints
{
    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/media")
            .RequireAuthorization();

        group.MapGetMediaDownloadEndpoints();
        group.MapGetThumbnailEndpoint();

        return endpoints;
    }
}
