using System.IO.Hashing;
using MediaStorage.Api.Common.Database.Entities;
using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Api.Common.Imaging;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Sync.UploadMedia;

public sealed class UploadMediaHandler(
    ISyncRepository repository,
    IStorageManager storage,
    IThumbnailService thumbnailService,
    IValidator<MediaUploadMetadata> validator,
    ILogger<UploadMediaHandler> logger) : ICommandHandler<UploadMediaCommand, UploadMediaSummary>
{
    public async Task<UploadMediaSummary> HandleAsync(UploadMediaCommand command, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        if (!await command.RequestStream.MoveNext(ct))
        {
            return new UploadMediaSummary
            {
                Success = false,
                ErrorMessage = "Stream ended before metadata received."
            };
        }

        if (command.RequestStream.Current.DataCase != UploadMediaChunk.DataOneofCase.Metadata)
        {
            return new UploadMediaSummary
            {
                Success = false,
                ErrorMessage = "First stream message must contain metadata."
            };
        }

        var meta = command.RequestStream.Current.Metadata;
        var validation = validator.Validate(meta);
        if (!validation.IsValid)
        {
            return new UploadMediaSummary
            {
                Success = false,
                ErrorMessage = validation.ErrorMessage
            };
        }

        var existingHashes = await repository.GetExistingHashesForUserAsync(
            command.Identity.UserId,
            new[] { meta.ContentHash },
            ct);

        if (existingHashes.TryGetValue(meta.ContentHash, out var existingMediaId))
        {
            logger.LogInformation("Skipping upload for hash {Hash}; already exists as {MediaId}", meta.ContentHash, existingMediaId);
            return new UploadMediaSummary
            {
                Success = true,
                MediaId = existingMediaId,
                BytesWritten = 0
            };
        }

        await repository.EnsureUserAndDeviceAsync(
            command.Identity.UserId,
            command.Identity.Email,
            command.Identity.DisplayName,
            command.Identity.PictureUrl,
            meta.DeviceId,
            now,
            ct);

        var targetFinalPath = storage.ResolveUserMediaPath(command.Identity.Email, meta.CreationDateUtc, meta.ContentHash, meta.FileName);
        var targetDir = Path.GetDirectoryName(targetFinalPath)!;
        if (!Directory.Exists(targetDir))
        {
            Directory.CreateDirectory(targetDir);
        }

        var tempPath = $"{targetFinalPath}.tmp.{Guid.NewGuid():N}";
        long bytesWritten = 0;
        var xxHash = new XxHash64();

        try
        {
            await using (var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024, FileOptions.Asynchronous))
            {
                while (await command.RequestStream.MoveNext(ct))
                {
                    if (command.RequestStream.Current.DataCase == UploadMediaChunk.DataOneofCase.Chunk)
                    {
                        var chunkBytes = command.RequestStream.Current.Chunk.Memory;
                        await fileStream.WriteAsync(chunkBytes, ct);
                        xxHash.Append(chunkBytes.Span);
                        bytesWritten += chunkBytes.Length;
                    }
                }
            }

            if (File.Exists(targetFinalPath))
            {
                File.Delete(targetFinalPath);
            }
            File.Move(tempPath, targetFinalPath);

            var mediaId = Guid.NewGuid().ToString("N");
            var relativePath = storage.GetRelativePath(targetFinalPath);

            var mediaEntity = new MediaEntity
            {
                Id = mediaId,
                UserId = command.Identity.UserId,
                UserEmail = command.Identity.Email,
                ContentHash = meta.ContentHash,
                FileName = string.IsNullOrWhiteSpace(meta.FileName) ? Path.GetFileName(targetFinalPath) : meta.FileName,
                MimeType = string.IsNullOrWhiteSpace(meta.MimeType) ? "application/octet-stream" : meta.MimeType,
                FileSize = bytesWritten,
                CreationDateUtc = meta.CreationDateUtc > 0 ? meta.CreationDateUtc : now,
                UploadedDateUtc = now,
                RelativeStoragePath = relativePath,
                ThumbnailPath = null,
                Width = meta.Width > 0 ? meta.Width : null,
                Height = meta.Height > 0 ? meta.Height : null,
                DurationMs = meta.DurationMs > 0 ? meta.DurationMs : null,
                DeviceId = string.IsNullOrWhiteSpace(meta.DeviceId) ? "unknown" : meta.DeviceId,
                OriginalFolderPath = meta.OriginalFolder
            };

            await repository.SaveMediaAsync(mediaEntity, ct);

            try
            {
                var thumbTargetPath = storage.ResolveUserThumbnailPath(command.Identity.Email, 256, meta.ContentHash);
                var thumbResult = await thumbnailService.GenerateThumbnailAsync(
                    targetFinalPath,
                    thumbTargetPath,
                    mediaEntity.MimeType,
                    targetSize: 256,
                    ct);

                if (thumbResult != null)
                {
                    await repository.UpdateThumbnailInfoAsync(
                        mediaId,
                        thumbResult.ThumbnailRelativePath,
                        thumbResult.OriginalWidth,
                        thumbResult.OriginalHeight,
                        ct);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Thumbnail generation failed for {MediaId}, continuing without thumbnail", mediaId);
            }

            return new UploadMediaSummary
            {
                Success = true,
                MediaId = mediaId,
                BytesWritten = bytesWritten
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error while uploading media");
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { /* ignore */ }
            }

            return new UploadMediaSummary
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
