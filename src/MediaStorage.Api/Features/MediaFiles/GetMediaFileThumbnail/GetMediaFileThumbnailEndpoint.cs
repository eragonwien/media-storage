namespace MediaStorage.Api.Features.MediaFiles.GetMediaFileThumbnail;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetMediaFileThumbnailEndpoint
{
    public static void MapGetMediaFileThumbnailEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/mediafiles/{id:int}/thumbnail",
            async Task<Results<PhysicalFileHttpResult, ProblemHttpResult>> (
                [FromRoute] int id,
                [FromServices] MediaStorageDbContext db,
                [FromServices] MasterChannel channel,
                [FromServices] IConfiguration configuration,
                CancellationToken cancellationToken = default) =>
            {
                var mediaFile = await db.MediaFiles.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

                if (mediaFile == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Media file '{id}' not found.");
                }

                var thumbnailFile = GetMediaFile(mediaFile, configuration);

                if (!thumbnailFile.Exists)
                {
                    // Schedule thumbnail generation.
                    await channel.ScheduleGenerateMediaThunmbnailAsync(mediaFile, cancellationToken);

                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Thumbnail for media file '{mediaFile.Id}' not found.");
                }

                return TypedResults.PhysicalFile(
                    thumbnailFile.FullName,
                    contentType: thumbnailFile.Name.GetContentType(),
                    enableRangeProcessing: true);
            })
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .AllowAnonymous()
            .WithOpenApi();
    }

    private static FileInfo GetMediaFile(
        MediaFile mediaFile,
        IConfiguration configuration)
    {
        return new FileInfo(configuration.ThumbnailPath(mediaFile));
    }
}
