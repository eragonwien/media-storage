using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.IO;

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

				if (upload.State == UploadState.Duplication)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: $"Upload '{id}' is a duplication and cannot be marked as completed.");
				}

				if (upload.State == UploadState.Completed)
				{
					return Results.Ok();
				}

				await db.Entry(upload).Reference(x => x.Category).LoadAsync(cancellationToken);

				var mediaFilePath = Path.Combine(configuration.MediaFileBaseDirectory(), context.User.Name(), upload.FileName);
				mediaFilePath.CreateDirectory();

				// Copy the uploaded file to the media file directory.
				using var uploadFileStream = File.OpenRead(upload.Path);
				using var mediaFileStream = File.Open(mediaFilePath, FileMode.Create);
				await uploadFileStream.CopyToAsync(mediaFileStream);

				// Delete the upload directory.
				Directory.Delete(Path.GetDirectoryName(upload.Path)!, true);

				var mediaFile = new MediaFile
				{
					Path = mediaFilePath,
					Hash = upload.Hash,
					FileName = Path.GetFileName(mediaFilePath),
					Extension = Path.GetExtension(mediaFilePath),
					ContentType = upload.ContentType,
					Size = mediaFileStream.Length,
					Category = upload.Category,
				};

				upload.State = UploadState.Completed;
				upload.MediaFile = mediaFile;

				await db.SaveChangesAsync(cancellationToken);

				return Results.Ok();
			})
			.Produces(StatusCodes.Status200OK)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}
