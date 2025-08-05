namespace MediaStorage.Api.Features.MediaFiles.GetMediaFiles;

using FluentValidation;
using MediaStorage.Shared.Features.Uploads.GetMediaFiles;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetMediaFilesEndpoint
{
    public static void MapGetMediaFilesEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/mediafiles",
            async (
                [AsParameters] GetMediaFilesRequest request,
                [FromServices] MediaStorageDbContext db,
                [FromServices] IValidator<GetMediaFilesRequest> validator,
                CancellationToken cancellationToken = default) =>
            {
                await validator.ValidateAndThrowAsync(request, cancellationToken);

                var mediaFiles = await db.MediaFiles
                    .OrderByDescending(x => x.Id)
                    .Skip(request.Skip)
                    .Take(request.Limit)
                    .Select(x => new GetMediaFilesResponseItem(x.Id, x.FileName, x.ContentType))
                    .ToListAsync(cancellationToken);

                return TypedResults.Ok(mediaFiles);
            })
            .Produces<List<GetMediaFilesResponseItem>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}

