using Microsoft.AspNetCore.Mvc;

namespace MediaStorage.Server.Api.Features.Storage.GetStorageOverview;

public static class GetStorageOverviewEndpoint
{
	public static void MapGetStorageOverviewEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapGet(
			"/api/storage/overview",
			(
				[FromServices] MediaStorageDbContext db,
				[FromServices] IConfiguration configuration,
				CancellationToken cancellationToken = default) =>
			{
				var rootPath = Path.GetPathRoot(configuration.MediaFileBaseDirectory());

				if (rootPath == null)
				{
					return Results.Conflict();
				}

				var driveInfo = new DriveInfo(rootPath);

				return Results.Ok(new GetStorageOverviewResponse(driveInfo.TotalSize, driveInfo.AvailableFreeSpace));
			})
			.Produces<GetStorageOverviewResponse>(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.Produces(StatusCodes.Status409Conflict)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}
