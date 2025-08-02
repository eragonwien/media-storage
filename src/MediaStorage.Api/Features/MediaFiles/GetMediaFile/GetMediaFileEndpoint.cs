namespace MediaStorage.Api.Features.MediaFiles.GetMediaFile;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetMediaFileEndpoint
{
    public static void MapGetMediaFileEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/mediafiles/{id:int}",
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

                var file = new FileInfo(mediaFile.Path);

                if (!file.Exists)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Thumbnail for media file '{id}' not found.");
                }

                return TypedResults.PhysicalFile(
                    file.FullName,
                    contentType: file.Name.GetContentType(),
                    fileDownloadName: file.Name,
                    enableRangeProcessing: true);
            })
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
