using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.MediaFiles.GetMediaFileThumbnail;

public static class GetMediaFileThumbnailEndpoint
{
	public static void MapGetMediaFileThumbnailEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapGet(
			"/api/v1/mediafiles/{id:int}/thumbnails",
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

				await db.Entry(mediaFile).Reference(x => x.Category).LoadAsync(cancellationToken);

				if (!mediaFile.Category!.HasThumbnailSupport())
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: $"Category '{mediaFile.Category.Type}' of media file '{id}' does not support thumbnail.");
				}

				var thumbnailFile = await GetMediaFilePath(mediaFile, channel, configuration, cancellationToken);

				if (!thumbnailFile.Exists)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status404NotFound,
						title: "Not Found",
						detail: $"Thumbnail for media file '{id}' not found.");
				}

				return Results.File(
					thumbnailFile.FullName,
					contentType: thumbnailFile.Name.GetContentType(),
					fileDownloadName: thumbnailFile.Name,
					enableRangeProcessing: true);
			})
			.Produces(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status409Conflict)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}

	private static async Task<FileInfo> GetMediaFilePath(MediaFile mediaFile, MasterChannel channel, IConfiguration configuration, CancellationToken cancellationToken = default)
	{
		var thumbnailFile = new FileInfo(configuration.ThumbnailPath(mediaFile));

		if (!thumbnailFile.Exists)
			// Schedule thumbnail generation.
			await channel.ScheduleGenerateMediaThunmbnailAsync(mediaFile, cancellationToken);

		return thumbnailFile;
	}
}