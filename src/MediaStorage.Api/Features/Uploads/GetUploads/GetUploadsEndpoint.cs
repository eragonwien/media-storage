namespace MediaStorage.Api.Features.Uploads.GetUploads;
using FluentValidation;
using MediaStorage.Shared.Common.Enums;
using MediaStorage.Shared.Features.Uploads.GetUploads;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetUploadsEndpoint
{
    public static void MapGetUploadsEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/uploads",
            async (
                [AsParameters] GetUploadsRequest request,
                [FromServices] MediaStorageDbContext db,
                [FromServices] IValidator<GetUploadsRequest> validator,
                CancellationToken cancellationToken = default) =>
            {
                await validator.ValidateAndThrowAsync(request, cancellationToken);

                var uploads = await db.Uploads
                    .Where(x => x.State == UploadState.Completed)
                    .OrderByDescending(x => x.Id)
                    .Skip(request.Skip)
                    .Take(request.Limit)
                    .Select(x => new GetUploadsResponseItem(
                        x.Id,
                        x.Guid,
                        x.FileName,
                        x.Size,
                        x.State,
                        new GetUploadsResponseItemCategory(x.Category!.Id, x.Category!.Type),
                        x.MediaFile != null ? new GetUploadsResponseItemMediaFile(x.MediaFile.Id, x.MediaFile.FileName, x.MediaFile.ContentType) : null))
                    .ToListAsync(cancellationToken);

                return TypedResults.Ok(uploads);
            })
            .Produces<List<GetUploadsResponseItem>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
