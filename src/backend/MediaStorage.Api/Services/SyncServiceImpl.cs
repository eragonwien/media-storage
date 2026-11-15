using System.IO.Hashing;
using Grpc.Core;
using MediaStorage.Api.Auth;
using MediaStorage.Api.Data;
using MediaStorage.Api.Data.Models;
using MediaStorage.Api.Imaging;
using MediaStorage.Api.Storage;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Services;

public class SyncServiceImpl : SyncService.SyncServiceBase
{
    private readonly IUserContext _userContext;
    private readonly IMediaRepository _repository;
    private readonly IStorageManager _storage;
    private readonly IThumbnailService _thumbnailService;
    private readonly ILogger<SyncServiceImpl> _logger;

    public SyncServiceImpl(
        IUserContext userContext,
        IMediaRepository repository,
        IStorageManager storage,
        IThumbnailService thumbnailService,
        ILogger<SyncServiceImpl> logger)
    {
        _userContext = userContext;
        _repository = repository;
        _storage = storage;
        _thumbnailService = thumbnailService;
        _logger = logger;
    }

    public override async Task<CheckCandidatesResponse> CheckCandidates(CheckCandidatesRequest request, ServerCallContext context)
    {
        var identity = _userContext.GetUserIdentity(context);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // Auto-upsert user and device records
        await _repository.UpsertUserAsync(new UserEntity
        {
            UserId = identity.UserId,
            Email = identity.Email,
            DisplayName = identity.DisplayName,
            PictureUrl = identity.PictureUrl,
            CreatedAtUtc = now,
            LastLoginUtc = now
        }, context.CancellationToken);

        if (!string.IsNullOrWhiteSpace(request.DeviceId))
        {
            await _repository.UpsertDeviceAsync(new DeviceEntity
            {
                DeviceId = request.DeviceId,
                UserId = identity.UserId,
                DeviceName = request.DeviceId,
                LastSeenUtc = now
            }, context.CancellationToken);
        }

        var candidateHashes = request.Candidates.Select(c => c.ContentHash).Distinct().ToList();
        var existingHashes = await _repository.GetExistingHashesForUserAsync(identity.UserId, candidateHashes, context.CancellationToken);

        var response = new CheckCandidatesResponse();
        foreach (var candidate in request.Candidates)
        {
            bool exists = existingHashes.TryGetValue(candidate.ContentHash, out var existingId);
            response.Results.Add(new CandidateCheckResult
            {
                ClientItemId = candidate.ClientItemId,
                ContentHash = candidate.ContentHash,
                AlreadyExists = exists,
                ExistingMediaId = exists ? existingId : string.Empty
            });
        }

        return response;
    }

    public override async Task<UploadMediaSummary> UploadMedia(IAsyncStreamReader<UploadMediaChunk> requestStream, ServerCallContext context)
    {
        var identity = _userContext.GetUserIdentity(context);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        if (!await requestStream.MoveNext(context.CancellationToken))
        {
            return new UploadMediaSummary
            {
                Success = false,
                ErrorMessage = "Stream ended before metadata received."
            };
        }

        if (requestStream.Current.DataCase != UploadMediaChunk.DataOneofCase.Metadata)
        {
            return new UploadMediaSummary
            {
                Success = false,
                ErrorMessage = "First stream message must contain metadata."
            };
        }

        var meta = requestStream.Current.Metadata;
        if (string.IsNullOrWhiteSpace(meta.ContentHash))
        {
            return new UploadMediaSummary
            {
                Success = false,
                ErrorMessage = "ContentHash is required in metadata."
            };
        }

        // Check if user already has this media file (deduplication check)
        var existingHashes = await _repository.GetExistingHashesForUserAsync(
            identity.UserId,
            new[] { meta.ContentHash },
            context.CancellationToken);

        if (existingHashes.TryGetValue(meta.ContentHash, out var existingMediaId))
        {
            _logger.LogInformation("Skipping upload for hash {Hash}; already exists as {MediaId}", meta.ContentHash, existingMediaId);
            return new UploadMediaSummary
            {
                Success = true,
                MediaId = existingMediaId,
                BytesWritten = 0
            };
        }

        // Ensure user & device are tracked
        await _repository.UpsertUserAsync(new UserEntity
        {
            UserId = identity.UserId,
            Email = identity.Email,
            DisplayName = identity.DisplayName,
            PictureUrl = identity.PictureUrl,
            CreatedAtUtc = now,
            LastLoginUtc = now
        }, context.CancellationToken);

        if (!string.IsNullOrWhiteSpace(meta.DeviceId))
        {
            await _repository.UpsertDeviceAsync(new DeviceEntity
            {
                DeviceId = meta.DeviceId,
                UserId = identity.UserId,
                DeviceName = meta.DeviceId,
                LastSeenUtc = now
            }, context.CancellationToken);
        }

        // Resolve user directory destination
        var targetFinalPath = _storage.ResolveUserMediaPath(identity.Email, meta.CreationDateUtc, meta.ContentHash, meta.FileName);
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
                while (await requestStream.MoveNext(context.CancellationToken))
                {
                    if (requestStream.Current.DataCase == UploadMediaChunk.DataOneofCase.Chunk)
                    {
                        var chunkBytes = requestStream.Current.Chunk.Memory;
                        await fileStream.WriteAsync(chunkBytes, context.CancellationToken);
                        xxHash.Append(chunkBytes.Span);
                        bytesWritten += chunkBytes.Length;
                    }
                }
            }

            // Move temp file to final path atomically
            if (File.Exists(targetFinalPath))
            {
                File.Delete(targetFinalPath);
            }
            File.Move(tempPath, targetFinalPath);

            var mediaId = Guid.NewGuid().ToString("N");
            var relativePath = _storage.GetRelativePath(targetFinalPath);

            var mediaEntity = new MediaEntity
            {
                Id = mediaId,
                UserId = identity.UserId,
                UserEmail = identity.Email,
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

            await _repository.InsertMediaAsync(mediaEntity, context.CancellationToken);

            // Attempt thumbnail generation
            try
            {
                var thumbTargetPath = _storage.ResolveUserThumbnailPath(identity.Email, 256, meta.ContentHash);
                var thumbResult = await _thumbnailService.GenerateThumbnailAsync(
                    targetFinalPath,
                    thumbTargetPath,
                    mediaEntity.MimeType,
                    targetSize: 256,
                    context.CancellationToken);

                if (thumbResult != null)
                {
                    await _repository.UpdateThumbnailPathAsync(
                        mediaId,
                        thumbResult.ThumbnailRelativePath,
                        thumbResult.Width,
                        thumbResult.Height,
                        context.CancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Thumbnail generation failed for {MediaId}, continuing without thumbnail", mediaId);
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
            _logger.LogError(ex, "Error while uploading media");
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
