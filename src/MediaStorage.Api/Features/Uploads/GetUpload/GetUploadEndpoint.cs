namespace MediaStorage.Api.Features.Uploads.GetUpload;

using MediaStorage.Shared.Features.Uploads.GetUpload;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetUploadThumbnailEndpoint
{
    public static void MapGetUploadEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/uploads/{id:int}",
            async Task<Results<Ok<GetUploadResponse>, ProblemHttpResult>> (
                [FromRoute] int id,
                [FromServices] MediaStorageDbContext db,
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

                await db.Entry(upload).Reference(x => x.Category).LoadAsync(cancellationToken);
                await db.Entry(upload).Reference(x => x.MediaFile).LoadAsync(cancellationToken);

                var response = new GetUploadResponse(
                    upload.Id,
                    upload.Guid,
                    upload.FileName,
                    upload.Size,
                    upload.State,
                    new GetUploadResponseCategory(upload.Category!.Id, upload.Category.Type),
                    upload.MediaFile != null ? new GetUploadResponseMediaFile(upload.MediaFile.Id, upload.MediaFile.FileName, upload.ContentType ?? "application/octet-stream") : null);

                return TypedResults.Ok(response);
            })
            .Produces<GetUploadResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}