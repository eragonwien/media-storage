namespace MediaStorage.Api.Features.Uploads.GetUploads;
using FluentValidation;
using MediaStorage.Api.Common.Enums;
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

                var query = db.Uploads
                    .Where(x => x.State == UploadState.Completed)
                    .OrderByDescending(x => x.Id)
                    .Include(x => x.Category)
                    .Include(x => x.MediaFile)
                    .AsQueryable();

                if (request.StartId.HasValue)
                    query = query.Where(x => x.Id < request.StartId.Value);

                if (request.Limit.HasValue)
                    query = query.Take(request.Limit.Value);

                var uploads = await query
                    .Select(x => new GetUploadsResponse.GetUploadsResponseItem(x))
                    .ToListAsync(cancellationToken);

                return TypedResults.Ok(new GetUploadsResponse(uploads));
            })
            .Produces<GetUploadsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
