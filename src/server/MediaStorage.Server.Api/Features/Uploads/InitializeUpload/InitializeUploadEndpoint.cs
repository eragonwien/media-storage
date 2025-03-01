using MediaStorage.Server.Data;
using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public static class InitializeUploadEndpoint
{
	public static void MapInitializeUploadEndpoint(this IEndpointRouteBuilder builder)
	{
		_ = builder.MapPost(
			"/api/v1/uploads/initialize",
			async (
				[FromBody] InitializeUploadRequest request,
				[FromServices] MediaStorageDbContext db,
				CancellationToken cancellationToken = default) =>
			{
				var category = await db.Categories.SingleOrDefaultAsync(x => x.Type == request.Path.GetCategoryType(), cancellationToken);

				if (category == null)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Category not found",
						detail: $"Category with type '{request.Path.GetCategoryType()}' not found.");
				}

				var upload = new Upload
				{
					OriginalPath = request.Path,
					Hash = request.Hash,
					FileName = Path.GetFileName(request.Path),
					Extension = Path.GetExtension(request.Path),
					State = UploadState.Initialized,
					ContentType = request.Path.GetContentType(),
					Category = category,
				};

				db.Uploads.Add(upload);
				await db.SaveChangesAsync(cancellationToken);

				var response = new InitializeUploadResponse
				{
					Id = upload.Id,
					Name = upload.FileName,
					Size = upload.Size,
					CategoryType = upload.Category.Type,
					State = upload.State,
				};

				return Results.Ok(response);
			})
			.Produces<InitializeUploadResponse>(StatusCodes.Status200OK)
			.ProducesValidationProblem()
			.ProducesProblem(StatusCodes.Status409Conflict)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}
