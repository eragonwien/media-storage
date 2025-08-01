namespace MediaStorage.Api.Features.Uploads.InitializeUpload;
using FluentValidation;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Common.Enums;
using MediaStorage.Api.Features.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class InitializeUploadEndpoint
{
    public static void MapInitializeUploadEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapPost(
            "/api/uploads/initialize",
            async Task<Results<Ok<InitializeUploadResponse>, ProblemHttpResult>> (
                [FromBody] InitializeUploadRequest request,
                [FromServices] MediaStorageDbContext db,
                [FromServices] IValidator<InitializeUploadRequest> validator,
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
                    // Notify the worker to remove the upload directory if the upload is a duplication.
                    await channel.ScheduleUploadDirectoryRemovalAsync(upload, cancellationToken);

                var response = new InitializeUploadResponse(upload);

                return TypedResults.Ok(response);
            })
            .Produces<InitializeUploadResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
