using Google.Protobuf;
using Grpc.Core;
using MediaStorage.Api.Auth;
using MediaStorage.Api.Data;
using MediaStorage.Api.Imaging;
using MediaStorage.Api.Storage;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Services;

public class MediaServiceImpl : MediaService.MediaServiceBase
{
    private readonly IUserContext _userContext;
    private readonly IMediaRepository _repository;
    private readonly IStorageManager _storage;
    private readonly IThumbnailService _thumbnailService;
    private readonly ILogger<MediaServiceImpl> _logger;

    public MediaServiceImpl(
        IUserContext userContext,
        IMediaRepository repository,
        IStorageManager storage,
        IThumbnailService thumbnailService,
        ILogger<MediaServiceImpl> logger)
    {
        _userContext = userContext;
        _repository = repository;
        _storage = storage;
        _thumbnailService = thumbnailService;
        _logger = logger;
    }

    public override async Task<MediaFeedResponse> GetMediaFeed(MediaFeedRequest request, ServerCallContext context)
    {
        var identity = _userContext.GetUserIdentity(context);
        var pageSize = request.PageSize <= 0 ? 50 : Math.Min(request.PageSize, 200);

        long? cursorTimestamp = null;
        if (!string.IsNullOrWhiteSpace(request.Cursor) && long.TryParse(request.Cursor, out var parsedCursor))
        {
            cursorTimestamp = parsedCursor;
        }

        // Fetch one extra item to accurately determine has_more
        var items = await _repository.GetMediaFeedAsync(
            identity.UserId,
            pageSize + 1,
            cursorTimestamp,
            string.IsNullOrWhiteSpace(request.FilterMimePrefix) ? null : request.FilterMimePrefix,
            context.CancellationToken);

        var hasMore = items.Count > pageSize;
        var resultItems = items.Take(pageSize).ToList();

        var response = new MediaFeedResponse
        {
            HasMore = hasMore,
            NextCursor = resultItems.Count > 0 ? resultItems[^1].CreationDateUtc.ToString() : string.Empty
        };

        foreach (var entity in resultItems)
        {
            response.Items.Add(new MediaItemDto
            {
                Id = entity.Id,
                ContentHash = entity.ContentHash,
                FileName = entity.FileName,
                MimeType = entity.MimeType,
                FileSize = entity.FileSize,
                CreationDateUtc = entity.CreationDateUtc,
                Width = entity.Width ?? 0,
                Height = entity.Height ?? 0,
                DurationMs = entity.DurationMs ?? 0,
                ThumbnailUrl = entity.ThumbnailPath ?? string.Empty
            });
        }

        return response;
    }

    public override async Task<MediaDetailsResponse> GetMediaDetails(MediaDetailsRequest request, ServerCallContext context)
    {
        var identity = _userContext.GetUserIdentity(context);
        var media = await _repository.GetMediaByIdAsync(request.MediaId, identity.UserId, context.CancellationToken);
        if (media == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Media {request.MediaId} not found"));
        }

        return new MediaDetailsResponse
        {
            Media = new MediaItemDto
            {
                Id = media.Id,
                ContentHash = media.ContentHash,
                FileName = media.FileName,
                MimeType = media.MimeType,
                FileSize = media.FileSize,
                CreationDateUtc = media.CreationDateUtc,
                Width = media.Width ?? 0,
                Height = media.Height ?? 0,
                DurationMs = media.DurationMs ?? 0,
                ThumbnailUrl = media.ThumbnailPath ?? string.Empty
            },
            OriginalPath = media.OriginalFolderPath ?? string.Empty,
            UploadDateUtc = media.UploadedDateUtc,
            DeviceName = media.DeviceId
        };
    }

    public override async Task GetThumbnail(
        ThumbnailRequest request,
        IServerStreamWriter<ThumbnailChunk> responseStream,
        ServerCallContext context)
    {
        var identity = _userContext.GetUserIdentity(context);
        var media = await _repository.GetMediaByIdAsync(request.MediaId, identity.UserId, context.CancellationToken);
        if (media == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Media {request.MediaId} not found"));
        }

        var targetSize = request.TargetSize <= 0 ? 256 : request.TargetSize;
        var thumbPath = _storage.ResolveUserThumbnailPath(identity.Email, targetSize, media.ContentHash);

        // If thumbnail does not exist on disk, attempt on-demand generation
        if (!File.Exists(thumbPath))
        {
            var sourcePath = _storage.GetAbsolutePath(media.RelativeStoragePath);
            if (File.Exists(sourcePath))
            {
                var thumbResult = await _thumbnailService.GenerateThumbnailAsync(
                    sourcePath,
                    thumbPath,
                    media.MimeType,
                    targetSize,
                    context.CancellationToken);

                if (thumbResult != null)
                {
                    await _repository.UpdateThumbnailPathAsync(
                        media.Id,
                        thumbResult.ThumbnailRelativePath,
                        thumbResult.Width,
                        thumbResult.Height,
                        context.CancellationToken);
                }
            }
        }

        if (!File.Exists(thumbPath))
        {
            throw new RpcException(new Status(StatusCode.NotFound, "Thumbnail not available"));
        }

        await using var fs = new FileStream(thumbPath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.Asynchronous);
        var buffer = new byte[64 * 1024];
        int bytesRead;
        while ((bytesRead = await fs.ReadAsync(buffer, context.CancellationToken)) > 0)
        {
            await responseStream.WriteAsync(new ThumbnailChunk
            {
                Data = ByteString.CopyFrom(buffer, 0, bytesRead)
            });
        }
    }

    public override async Task GetMediaDownload(
        MediaDownloadRequest request,
        IServerStreamWriter<MediaDownloadChunk> responseStream,
        ServerCallContext context)
    {
        var identity = _userContext.GetUserIdentity(context);
        var media = await _repository.GetMediaByIdAsync(request.MediaId, identity.UserId, context.CancellationToken);
        if (media == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Media {request.MediaId} not found"));
        }

        var fullPath = _storage.GetAbsolutePath(media.RelativeStoragePath);
        if (!File.Exists(fullPath))
        {
            throw new RpcException(new Status(StatusCode.NotFound, "Media file missing from storage"));
        }

        await using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.Asynchronous);
        var buffer = new byte[64 * 1024];
        int bytesRead;
        while ((bytesRead = await fs.ReadAsync(buffer, context.CancellationToken)) > 0)
        {
            await responseStream.WriteAsync(new MediaDownloadChunk
            {
                Data = ByteString.CopyFrom(buffer, 0, bytesRead)
            });
        }
    }
}
