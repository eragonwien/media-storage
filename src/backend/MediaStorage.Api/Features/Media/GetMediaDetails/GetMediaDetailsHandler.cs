using Grpc.Core;
using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Media.GetMediaDetails;

public sealed class GetMediaDetailsHandler(
    IMediaFeedRepository repository,
    IValidator<GetMediaDetailsQuery> validator) : IQueryHandler<GetMediaDetailsQuery, MediaDetailsResponse>
{
    public async Task<MediaDetailsResponse> HandleAsync(GetMediaDetailsQuery query, CancellationToken ct = default)
    {
        var validation = validator.Validate(query);
        if (!validation.IsValid)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, validation.ErrorMessage!));
        }

        var media = await repository.GetByIdAsync(query.Request.MediaId, query.Identity.UserId, ct)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Media {query.Request.MediaId} not found"));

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
}
