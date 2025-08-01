namespace MediaStorage.Api.Features.Storage.GetStorageOverview;

using MediaStorage.Shared.Features.Storage.GetStorageOverview;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

public static class GetStorageOverviewEndpoint
{
    public static void MapGetStorageOverviewEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/storage/overview",
            Results<Ok<GetStorageOverviewResponse>, ProblemHttpResult> (
                [FromServices] MediaStorageDbContext db,
                [FromServices] IConfiguration configuration,
                CancellationToken cancellationToken = default) =>
            {
                var rootPath = Path.GetPathRoot(configuration.MediaFileBaseDirectory());

                if (rootPath == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: $"Unable to determine drive path.");
                }

                var driveInfo = new DriveInfo(rootPath);

                return TypedResults.Ok(new GetStorageOverviewResponse(driveInfo.TotalSize, driveInfo.AvailableFreeSpace));
            })
            .Produces<GetStorageOverviewResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}
