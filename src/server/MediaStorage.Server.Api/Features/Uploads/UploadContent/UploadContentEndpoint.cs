using FluentValidation;
using MediaStorage.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.Uploads.UploadContent;

public static class UploadContentEndpoint
{
	public static void MapUploadContentEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapPost(
			"/api/v1/uploads/{id:int}/content",
			async (
				[FromRoute] int id,
				IFormFile file,
				[FromServices] MediaStorageDbContext db,
				[FromServices] IValidator<IFormFile> validator,
				CancellationToken cancellationToken = default) =>
			{
				await validator.ValidateAndThrowAsync(file, cancellationToken);

				var upload = await db.Uploads.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

				if (upload == null)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status404NotFound,
						title: "Not Found",
						detail: $"Upload '{id}' not found.");
				}

				if (upload.IsCompleted())
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: $"Upload '{id}' is already completed and can no longer be changed.");
				}

				if (upload.FileName != file.FileName)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: "Content type does not match.");
				}

				if (upload.ContentType != file.ContentType)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: "File name does not match.");
				}

				using var sourceStream = file.OpenReadStream();

				if (!await sourceStream.HasEqualSha256HashAsync(upload.Hash))
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: "Hash does not match.");
				}

				var directoryName = Path.GetDirectoryName(upload.Path);

				if (!string.IsNullOrEmpty(directoryName))
				{
					Directory.CreateDirectory(directoryName);
				}

				// Copy the uploaded file to the upload directory.
				using var targetStream = File.Open(upload.Path, FileMode.Create);
				await sourceStream.CopyToAsync(targetStream, cancellationToken);

				// Update the upload state and size.
				upload.Size = file.Length;
				upload.State = Data.Enums.UploadState.Pending;

				await db.SaveChangesAsync(cancellationToken);

				return Results.Ok();
			})
			.Produces(StatusCodes.Status200OK)
			.ProducesValidationProblem()
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status409Conflict)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.DisableAntiforgery()
			.WithOpenApi();
	}
}
