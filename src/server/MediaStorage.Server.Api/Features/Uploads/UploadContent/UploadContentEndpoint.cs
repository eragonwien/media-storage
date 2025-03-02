using FluentValidation;
using MediaStorage.Server.Api.Features.Uploads.InitializeUpload;
using MediaStorage.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.Uploads.UploadContent;

public static class UploadContentEndpoint
{
	public static void MapInitializeUploadEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapPost(
			"/api/v1/uploads/{id:int}/content",
			async (
				[FromRoute] int id,
				[FromBody] UploadContentRequest request,
				[FromServices] MediaStorageDbContext db,
				[FromServices] IValidator<UploadContentRequest> validator,
				CancellationToken cancellationToken = default) =>
			{
				await validator.ValidateAndThrowAsync(request, cancellationToken);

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

				// Copy the uploaded file to the upload directory.
				using var sourceStream = request.File!.OpenReadStream();
				using var targetStream = File.Create(upload.Path);
				await sourceStream.CopyToAsync(targetStream, cancellationToken);

				// Update the upload state and size.
				upload.Size = request.File.Length;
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
			.WithOpenApi();
	}
}
