namespace MediaStorage.Api.Features.Uploads.GetUploadsCount;

using MediaStorage.Shared.Common.Enums;
using MediaStorage.Shared.Features.Uploads.GetUploadsCount;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetUploadsCountEndpoint
{
    public static void MapGetUploadsCountEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/uploads/count",
            async (
                [FromServices] MediaStorageDbContext db,
                CancellationToken cancellationToken = default) =>
            {
                var completedCount = await db.Uploads.CountAsync(x => x.State == UploadState.Completed, cancellationToken);

                return TypedResults.Ok(new GetUploadsCountResponse(completedCount));
            })
            .Produces<GetUploadsCountResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
