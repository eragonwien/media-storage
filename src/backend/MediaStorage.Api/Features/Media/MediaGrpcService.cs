using Google.Protobuf;
using Grpc.Core;
using MediaStorage.Api.Common.Auth;
using MediaStorage.Api.Features.Media.GetMediaDetails;
using MediaStorage.Api.Features.Media.GetMediaDownload;
using MediaStorage.Api.Features.Media.GetMediaFeed;
using MediaStorage.Api.Features.Media.GetThumbnail;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Media;

public class MediaGrpcService(
    IUserContext userContext,
    IDispatcher dispatcher) : MediaService.MediaServiceBase
{
    public override Task<MediaFeedResponse> GetMediaFeed(MediaFeedRequest request, ServerCallContext context)
    {
        var identity = userContext.GetUserIdentity(context);
        return dispatcher.QueryAsync<GetMediaFeedQuery, MediaFeedResponse>(
            new GetMediaFeedQuery(identity, request), context.CancellationToken);
    }

    public override Task<MediaDetailsResponse> GetMediaDetails(MediaDetailsRequest request, ServerCallContext context)
    {
        var identity = userContext.GetUserIdentity(context);
        return dispatcher.QueryAsync<GetMediaDetailsQuery, MediaDetailsResponse>(
            new GetMediaDetailsQuery(identity, request), context.CancellationToken);
    }

    public override async Task GetThumbnail(
        ThumbnailRequest request,
        IServerStreamWriter<ThumbnailChunk> responseStream,
        ServerCallContext context)
    {
        var identity = userContext.GetUserIdentity(context);
        var thumb = await dispatcher.QueryAsync<GetThumbnailQuery, GetThumbnailResponse?>(
            new GetThumbnailQuery(request.MediaId, request.TargetSize, identity), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "Thumbnail not available"));

        await StreamFileAsync(
            thumb.FilePath,
            bytes => responseStream.WriteAsync(new ThumbnailChunk { Data = bytes }),
            context.CancellationToken);
    }

    public override async Task GetMediaDownload(
        MediaDownloadRequest request,
        IServerStreamWriter<MediaDownloadChunk> responseStream,
        ServerCallContext context)
    {
        var identity = userContext.GetUserIdentity(context);
        var download = await dispatcher.QueryAsync<GetMediaDownloadQuery, GetMediaDownloadResponse?>(
            new GetMediaDownloadQuery(request.MediaId, identity), context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "Media file missing from storage"));

        await StreamFileAsync(
            download.FilePath,
            bytes => responseStream.WriteAsync(new MediaDownloadChunk { Data = bytes }),
            context.CancellationToken);
    }

    private static async Task StreamFileAsync(
        string filePath,
        Func<ByteString, Task> writeChunk,
        CancellationToken ct)
    {
        await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.Asynchronous);
        var buffer = new byte[64 * 1024];
        int bytesRead;
        while ((bytesRead = await fs.ReadAsync(buffer, ct)) > 0)
        {
            await writeChunk(ByteString.CopyFrom(buffer, 0, bytesRead));
        }
    }
}
