using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.MediaFiles.GetMediaFile;

public static class GetMediaFileEndpoint
{
	public static void MapGetMediaFileEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapGet(
			"/api/v1/mediafiles/{id:int}",
			async (
				[FromRoute] int id,
				[FromServices] MediaStorageDbContext db,
				[FromServices] MasterChannel channel,
				[FromServices] IConfiguration configuration,
				CancellationToken cancellationToken = default) =>
			{
				var mediaFile = await db.MediaFiles.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

				if (mediaFile == null)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status404NotFound,
						title: "Not Found",
						detail: $"Media file '{id}' not found.");
				}

				var file = new FileInfo(mediaFile.Path);

				if (!file.Exists)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status404NotFound,
						title: "Not Found",
						detail: $"Thumbnail for media file '{id}' not found.");
				}

				return Results.File(
					file.FullName,
					contentType: file.Name.GetContentType(),
					fileDownloadName: file.Name,
					enableRangeProcessing: true);
			})
			.Produces(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}