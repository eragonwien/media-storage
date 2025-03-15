using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Api.Features.Uploads.GetUpload;
using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Entities;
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
				[AsParameters] GetMediaFileRequest request,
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

				return Results.File(
					await GetMediaFilePath(mediaFile, request.Quality, channel, configuration, cancellationToken),
					contentType: mediaFile.ContentType,
					fileDownloadName: mediaFile.FileName,
					enableRangeProcessing: true);
			})
			.Produces(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}

	private static async Task<string> GetMediaFilePath(MediaFile mediaFile, MediaFileQuality? quality, MasterChannel channel, IConfiguration configuration, CancellationToken cancellationToken = default)
	{
		if (quality.HasValue && quality.Value == MediaFileQuality.Low)
		{
			var thumbnailPath = configuration.ThumbnailPath(mediaFile);

			if (File.Exists(thumbnailPath))
				return thumbnailPath;

			// Schedule thumbnail generation.
			await channel.ScheduleGenerateMediaThunmbnailAsync(mediaFile, cancellationToken);
		}

		return mediaFile.Path;
	}
}