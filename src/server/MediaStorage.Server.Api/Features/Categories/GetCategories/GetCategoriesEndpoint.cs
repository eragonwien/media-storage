using MediaStorage.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.Categories.GetCategories;

public static class GetCategoriesEndpoint
{
	public static void MapGetCategoriesEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapGet(
			"/api/v1/categories",
			async (
				[FromServices] MediaStorageDbContext db,
				[FromServices] IConfiguration configuration,
				CancellationToken cancellationToken = default) =>
			{
				var driveInfo = new DriveInfo(Path.GetPathRoot(configuration.MediaFileBaseDirectory())!);
				var categories = await db.Categories
					.OrderBy(x => x.Type)
					.Include(x => x.MediaFiles)
					.Select(x => new GetCategoriesResponse.GetCategoriesResponseItem(x, driveInfo))
					.ToListAsync(cancellationToken);


				return Results.Ok(new GetCategoriesResponse(categories));
			})
			.Produces<GetCategoriesResponse>(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}