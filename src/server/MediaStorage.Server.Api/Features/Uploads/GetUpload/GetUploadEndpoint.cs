using FluentValidation;
using MediaStorage.Server.Api.Features.Uploads.GetUploads;
using MediaStorage.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.Uploads.GetUpload;

public static class GetUploadEndpoint
{
	public static void MapGetUploadEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapGet(
			"/api/v1/uploads/{id:int}",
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

				var response = new GetUploadResponse
				{
					Id = upload.Id,
					Guid = upload.Guid,
					Name = upload.FileName,
					Size = upload.Size,
					State = upload.State,
					Category = new GetUploadResponse.GetUploadResponseCategory
					{
						Id = upload.Category!.Id,
						Name = upload.Category.Name,
						Type = upload.Category.Type,
					},
				};

				return Results.Ok();
			})
			.Produces(StatusCodes.Status200OK)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}