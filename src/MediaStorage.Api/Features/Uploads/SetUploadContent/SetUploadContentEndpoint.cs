namespace MediaStorage.Api.Features.Uploads.SetUploadContent;
using FluentValidation;
using MediaStorage.Shared.Common.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class UploadContentEndpoint
{
    public static void SetUploadContentEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapPost(
            "/api/uploads/{id:int}/content",
            async Task<Results<Ok, ProblemHttpResult>> (
                [FromRoute] int id,
                [FromForm] IFormFile file,
                [FromServices] MediaStorageDbContext db,
                [FromServices] IValidator<IFormFile> validator,
                CancellationToken cancellationToken = default) =>
            {
                await validator.ValidateAndThrowAsync(file, cancellationToken);

                var upload = await db.Uploads.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

                if (upload == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Upload '{id}' not found.");
                }

                if (upload.IsCompleted)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: $"Upload '{id}' is already completed and can no longer be changed.");
                }

                if (upload.FileName != file.FileName)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: "File name does not match.");
                }

                using var sourceStream = file.OpenReadStream();

                if (!await sourceStream.HasEqualSha256HashAsync(upload.Hash, cancellationToken))
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: "Hash does not match.");
                }

                // Copy the uploaded file to the upload directory.
                upload.Path.CreateDirectory();
                using var targetStream = File.Open(upload.Path, FileMode.Create);
                await sourceStream.CopyToAsync(targetStream, cancellationToken);

                // Update the upload.
                upload.Size = file.Length;
                upload.State = UploadState.ContentReady;

                await db.SaveChangesAsync(cancellationToken);

                return TypedResults.Ok();
            })
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithOpenApi();
    }
}
