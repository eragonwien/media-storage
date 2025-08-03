namespace MediaStorage.Api.Features.MediaFiles.GetMediaFileThumbnail;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Features.Shared;
using MediaStorage.Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static class GetMediaFileThumbnailEndpoint
{
    public static void MapGetMediaFileThumbnailEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet(
            "/api/mediafileThumbnails/{uploadGuid:guid}",
            async Task<Results<PhysicalFileHttpResult, ProblemHttpResult>> (
                [FromRoute] Guid uploadGuid,
                [FromServices] MediaStorageDbContext db,
                [FromServices] MasterChannel channel,
                [FromServices] IConfiguration configuration,
                CancellationToken cancellationToken = default) =>
            {
                var upload = await db.Uploads.SingleOrDefaultAsync(x => x.Guid == uploadGuid, cancellationToken);

                if (upload == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Upload '{uploadGuid}' not found.");
                }

                await db.Entry(upload)
                    .Reference(x => x.MediaFile)
                    .Query()
                    .Include(x => x.Category)
                    .LoadAsync(cancellationToken);

                if (upload.MediaFile == null)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: $"Upload '{uploadGuid}' is not linked to any media files.");
                }

                if (!upload.MediaFile.Category!.HasThumbnailSupport())
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Conflict",
                        detail: $"Category '{upload.MediaFile.Category.Type}' of media file '{upload.MediaFile.Id}' does not support thumbnail.");
                }

                var thumbnailFile = await GetMediaFilePath(upload.MediaFile, channel, configuration, cancellationToken);

                if (!thumbnailFile.Exists)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"Thumbnail for media file '{upload.MediaFile.Id}' not found.");
                }

                return TypedResults.PhysicalFile(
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
            .AllowAnonymous()
            .WithOpenApi();
    }

    private static async Task<FileInfo> GetMediaFilePath(
        MediaFile mediaFile,
        MasterChannel channel,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var thumbnailFile = new FileInfo(configuration.ThumbnailPath(mediaFile));

        if (!thumbnailFile.Exists)
        {
            // Schedule thumbnail generation.
            await channel.ScheduleGenerateMediaThunmbnailAsync(mediaFile, cancellationToken);
        }

        return thumbnailFile;
    }
}
