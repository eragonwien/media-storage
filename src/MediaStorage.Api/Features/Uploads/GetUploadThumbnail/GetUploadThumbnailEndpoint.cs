namespace MediaStorage.Api.Features.Uploads.GetUpload;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared;
using MediaStorage.Shared.Features.Uploads.GetUpload;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

public static class GetUploadThumbnailEndpoint
{
    public static void MapGetUploadThumbnailEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/uploads/{id:int}/thumbnail",
            async Task<Results<PhysicalFileHttpResult, ProblemHttpResult>> (
                [FromRoute] int id,
                [FromServices] MediaStorageDbContext db,
                [FromServices] MasterChannel channel,
                [FromServices] IConfiguration configuration,
                CancellationToken cancellationToken = default) =>
            {
                var upload = await db.Uploads.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

                if (upload == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Upload '{id}' not found.");
                }

                await db.Entry(upload).Reference(x => x.MediaFile).LoadAsync(cancellationToken);

                if (upload.MediaFile == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Media file '{id}' not found.");
                }

                var thumbnailFile = new FileInfo(configuration.ThumbnailPath(upload.MediaFile));

                if (!thumbnailFile.Exists)
                {
                    // Schedule thumbnail generation.
                    await channel.ScheduleGenerateMediaThunmbnailAsync(upload.MediaFile, cancellationToken);

                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Thumbnail for media file '{upload.MediaFile.Id}' not found.");
                }

                return TypedResults.PhysicalFile(
                    thumbnailFile.FullName,
                    contentType: thumbnailFile.Name.GetContentType(),
                    enableRangeProcessing: true);
            })
            .Produces<GetUploadResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .AllowAnonymous()
            .WithOpenApi();
    }
}
