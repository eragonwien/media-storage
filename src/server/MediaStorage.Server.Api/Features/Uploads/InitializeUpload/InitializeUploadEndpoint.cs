using FluentValidation;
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
		builder.MapPost(
			"/api/v1/uploads/initialize",
			async (
				[FromBody] InitializeUploadRequest request,
				[FromServices] MediaStorageDbContext db,
				[FromServices] IValidator<InitializeUploadRequest> validator,
				[FromServices] IConfiguration configuration,
				CancellationToken cancellationToken = default) =>
			{
				await validator.ValidateAndThrowAsync(request, cancellationToken);

				var category = await db.Categories.SingleOrDefaultAsync(x => x.Type == request.Path!.GetCategoryType(), cancellationToken);

				if (category == null)
				{
					return Results.Problem(
						statusCode: StatusCodes.Status409Conflict,
						title: "Conflict",
						detail: $"Category with type '{request.Path!.GetCategoryType()}' not found.");
				}

				var path = request.Path!;
				var filename = Path.GetFileName(request.Path)!;
				var uploadGuid = Guid.NewGuid();

				var upload = new Upload
				{
					Guid = uploadGuid,
					OriginalPath = path,
					Path = Path.Combine(configuration.UploadBaseDirectory(), uploadGuid.ToString("D"), filename),
					Hash = request.Hash!,
					FileName = filename,
					Extension = Path.GetExtension(path),
					State = UploadState.Initialized,
					ContentType = path.GetContentType(),
					Category = category,
				};

				db.Uploads.Add(upload);

				// If the uploaded already exists, mark it as a duplication.
				var duplicateMediaFile = await db.MediaFiles.SingleOrDefaultAsync(x => x.Hash == request.Hash, cancellationToken);
				if (duplicateMediaFile != null)
				{
					upload.State = UploadState.Duplication;
					upload.MediaFile = duplicateMediaFile;
				}

				await db.SaveChangesAsync(cancellationToken);

				var response = new InitializeUploadResponse
				{
					Id = upload.Id,
					Guid = upload.Guid,
					Name = upload.FileName,
					Size = upload.Size,
					State = upload.State,
					Category = new InitializeUploadResponse.InitializeUploadResponseCategory
					{
						Id = upload.Category!.Id,
						Name = upload.Category.Name,
						Type = upload.Category.Type,
					},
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
