namespace MediaStorage.Api.Features.Uploads.CreateUpload;
using FluentValidation;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared;
using MediaStorage.Shared.Common.Enums;
using MediaStorage.Shared.Features.Uploads.CreateUpload;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class CreateUploadEndpoint
{
    public static void MapInitializeUploadEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapPost(
            "/api/uploads",
            async Task<Results<Ok<CreateUploadResponse>, ProblemHttpResult>> (
                [FromBody] CreateUploadRequest request,
                [FromServices] MediaStorageDbContext db,
                [FromServices] IValidator<CreateUploadRequest> validator,
                [FromServices] IConfiguration configuration,
                [FromServices] TimeProvider timeProvider,
                [FromServices] MasterChannel channel,
                CancellationToken cancellationToken = default) =>
            {
                await validator.ValidateAndThrowAsync(request, cancellationToken);

                var category = await db.Categories.SingleOrDefaultAsync(x => x.Type == request.Path!.GetCategoryType(), cancellationToken);

                if (category == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: $"Category with type '{request.Path!.GetCategoryType()}' not found.");
                }

                var path = request.Path!;
                var filename = Path.GetFileName(request.Path)!;
                var uploadGuid = Guid.NewGuid();
                var requestHash = request.Hash!.ToStandardHashString();

                var upload = new Upload
                {
                    Guid = uploadGuid,
                    OriginalPath = path,
                    Path = Path.Combine(configuration.UploadBaseDirectory(), uploadGuid.ToString("D"), filename),
                    Hash = requestHash,
                    FileName = filename,
                    Extension = Path.GetExtension(path),
                    State = UploadState.Initialized,
                    ContentType = filename.GetContentType(),
                    Category = category,
                    Created = timeProvider.GetUtcNow().UtcDateTime,
                };

                db.Uploads.Add(upload);

                // If the uploaded already exists, mark it as a duplication.
                var duplicateMediaFile = await db.MediaFiles.SingleOrDefaultAsync(x => x.Hash == requestHash, cancellationToken);
                if (duplicateMediaFile != null)
                {
                    upload.State = UploadState.Duplication;
                    upload.MediaFile = duplicateMediaFile;
                    upload.Size = duplicateMediaFile.Size;
                }

                await db.SaveChangesAsync(cancellationToken);

                if (upload.State == UploadState.Duplication)
                {
                    // Notify the worker to remove the upload directory if the upload is a duplication.
                    await channel.ScheduleUploadDirectoryRemovalAsync(upload, cancellationToken);
                }

                var response = new CreateUploadResponse(upload.Id, upload.Guid, upload.FileName, upload.Size, upload.State, new CreateUploadResponseCategory(upload.Category.Id, upload.Category.Type));

                return TypedResults.Ok(response);
            })
            .Produces<CreateUploadResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
