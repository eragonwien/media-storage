using FluentValidation;
using MediaStorage.Server.Api.Features.Uploads.UploadContent;
using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

				upload.State = UploadState.Completed;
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
