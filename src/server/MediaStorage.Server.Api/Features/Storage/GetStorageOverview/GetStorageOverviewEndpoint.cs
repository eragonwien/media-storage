using MediaStorage.Server.Api.Features.Storage.CalculateStorageStatus;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.Storage.GetStorageOverview;

public static class GetStorageOverviewEndpoint
{
	public static void MapGetStorageOverviewEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapGet(
			"/api/storage/overview",
			async (
				[FromServices] MediaStorageDbContext db,
				[FromServices] ICalculateStorageStatusService calculateStorageStatusService,
				CancellationToken cancellationToken = default) =>
			{
				var status = await db.StorageStatuses
					.OrderByDescending(x => x.Id)
					.FirstOrDefaultAsync(cancellationToken);

				if (status == null)
				{
					status = await calculateStorageStatusService.CalculateAsync(cancellationToken);

					db.StorageStatuses.Add(status);
					await db.SaveChangesAsync(cancellationToken);
				}

				return new GetStorageOverviewResponse(status.TotalSize, status.AvailableFreeSpace);
			})
			.Produces<GetStorageOverviewResponse>(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}
