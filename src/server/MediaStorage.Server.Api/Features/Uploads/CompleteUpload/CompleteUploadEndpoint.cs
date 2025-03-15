using MediaStorage.Server.Api.Features.MediaFiles.GenerateMediaThunmbnail;
using MediaStorage.Server.Api.Features.Shared;
using MediaStorage.Server.Api.Features.Uploads.CleanupUpload;
using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace MediaStorage.Server.Api.Features.Uploads.CompleteUpload;

public static class CompleteUploadEndpoint
{
	public static void MapCompleteUploadEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapPost(
			"/api/v1/uploads/{id:int}/complete",
			async (
				[FromRoute] int id,
				[FromServices] MediaStorageDbContext db,
				[FromServices] IConfiguration configuration,
				[FromServices] TimeProvider timeProvider,
				[FromServices] MasterChannel channel,
				HttpContext context,
				CancellationToken cancellationToken = default) =>
			{
				var upload = await db.Uploads.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

				if (upload == null)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status404NotFound,
						title: "Not Found",
						detail: $"Upload '{id}' not found.");
				}

				if (upload.State != UploadState.ContentReady)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: $"Upload '{id}' currently has state '{upload.State}' and cannot be marked as completed.");
				}

				// If the uploaded already exists, mark upload as a duplication & not creating new media file.
				if (await db.MediaFiles.AnyAsync(x => x.Hash == upload.Hash))
				{
					upload.State = UploadState.Duplication;
				}
				else
				{
					await db.Entry(upload).Reference(x => x.Category).LoadAsync(cancellationToken);

					var mediaFile = new MediaFile
					{
						Path = Path.Combine(configuration.MediaFileBaseDirectory(), context.User.Name().ToLower(), upload.FileName).ToUniqueFilePath(),
						Hash = upload.Hash,
						FileName = upload.FileName,
						Extension = upload.Extension,
						ContentType = upload.ContentType ?? "application/octet-stream",
						Size = upload.Size,
						Category = upload.Category,
						Created = timeProvider.GetUtcNow().UtcDateTime,
					};

					upload.State = UploadState.Completed;
					upload.MediaFile = mediaFile;

					// Copy the upload file.
					await upload.Path.CopyFileAsync(mediaFile.Path);
				}

				await db.SaveChangesAsync(cancellationToken);

				// Trigger removal of upload directory.
				await channel.RemoveUploadDirectoryChannel.Writer.WriteAsync(new RemoveUploadDirectoryMessage(upload.Id), cancellationToken);

				// Trigger thumbnail generation.
				if (upload.MediaFileId.HasValue)
				{
					await channel.GenerateMediaThunmbnailChannel.Writer.WriteAsync(new GenerateMediaThunmbnailMessage(upload.MediaFileId.Value), cancellationToken);
				}

				return Results.Ok();
			})
			.Produces(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}
