namespace MediaStorage.Api.Features.Uploads.CompleteUpload;
using MediaStorage.Api;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared.Common.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class CompleteUploadEndpoint
{
    public static void MapCompleteUploadEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapPost(
            "/api/uploads/{id:int}/complete",
            async Task<Results<Ok, ProblemHttpResult>> (
                [FromRoute] int id,
                [FromServices] MediaStorageDbContext db,
                [FromServices] IConfiguration configuration,
                [FromServices] TimeProvider timeProvider,
                [FromServices] MasterChannel channel,
                HttpContext context,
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

                if (upload.State != UploadState.ContentReady)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: $"Upload '{id}' currently has state '{upload.State}' and cannot be marked as completed.");
                }

                if (string.IsNullOrEmpty(upload.Hash))
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Bad Request",
                        detail: $"Upload '{id}' does not have any hash values and cannot be marked as completed.");
                }

                // If the uploaded already exists, mark upload as a duplication & not creating new media file.
                var duplicateMediaFile = await db.MediaFiles.SingleOrDefaultAsync(x => x.Hash == upload.Hash, cancellationToken);

                if (duplicateMediaFile != null)
                {
                    upload.State = UploadState.Duplication;
                    upload.MediaFile = duplicateMediaFile;
                }
                else
                {
                    await db.Entry(upload).Reference(x => x.Category).LoadAsync(cancellationToken);

                    var mediaFile = new MediaFile
                    {
                        Path = Path.Combine(configuration.MediaFileBaseDirectory(), context.User.Name().ToLowerInvariant(), upload.FileName).ToUniqueFilePath(),
                        Hash = upload.Hash,
                        FileName = upload.FileName,
                        Extension = upload.Extension,
                        ContentType = upload.ContentType ?? "application/octet-stream",
                        Size = upload.Size,
                        Category = upload.Category,
                        Created = timeProvider.GetUtcNow().UtcDateTime,
                    };

                    upload.State = UploadState.Completed;
                    upload.MediaFile = mediaFile;

                    // Copy the upload file.
                    await upload.Path.CopyFileAsync(mediaFile.Path);
                }

                await db.SaveChangesAsync(cancellationToken);

                // Schedule the upload directory removal & thumbnail generation.
                await channel.ScheduleUploadDirectoryRemovalAsync(upload, cancellationToken);
                await channel.ScheduleGenerateMediaThunmbnailAsync(upload.MediaFile, cancellationToken);

                return TypedResults.Ok();
            })
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
