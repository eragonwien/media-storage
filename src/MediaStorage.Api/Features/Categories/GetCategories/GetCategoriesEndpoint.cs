namespace MediaStorage.Api.Features.Categories.GetCategories;

using MediaStorage.Shared.Features.Categories.GetCategories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetCategoriesEndpoint
{
    public static void MapGetCategoriesEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/categories",
            async (
                [FromServices] MediaStorageDbContext db,
                [FromServices] IConfiguration configuration,
                CancellationToken cancellationToken = default) =>
            {
                var driveInfo = new DriveInfo(Path.GetPathRoot(configuration.MediaFileBaseDirectory())!);
                var categories = await db.Categories
                    .OrderBy(x => x.Type)
                    .Include(x => x.MediaFiles)
                    .Select(x => new GetCategoriesResponseItem(x.Id, x.Type, x.MediaFiles!.Count, x.MediaFiles!.Sum(y => y.Size)))
                    .ToListAsync(cancellationToken);


                return TypedResults.Ok(categories);
            })
            .Produces<List<GetCategoriesResponseItem>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization()
            .WithOpenApi();
    }
}