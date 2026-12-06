using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetThumbnail;

public sealed class GetThumbnailHandler(
    IMediaFeedRepository repository,
    IStorageManager storage,
    IValidator<GetThumbnailQuery> validator) : IQueryHandler<GetThumbnailQuery, GetThumbnailResponse?>
{
    public async Task<GetThumbnailResponse?> HandleAsync(GetThumbnailQuery query, CancellationToken ct = default)
    {
        var validation = validator.Validate(query);
        if (!validation.IsValid)
        {
            return null;
        }

        var media = query.Identity != null
            ? await repository.GetByIdAsync(query.MediaId, query.Identity.UserId, ct)
            : await repository.GetByIdForAdminAsync(query.MediaId, ct);

        if (media == null)
        {
            return null;
        }

        var targetSize = Math.Clamp(query.TargetSize <= 0 ? 256 : query.TargetSize, 64, 1024);
        var email = query.Identity?.Email ?? media.UserEmail;
        var thumbPath = storage.ResolveUserThumbnailPath(email, targetSize, media.ContentHash);

        return File.Exists(thumbPath) ? new GetThumbnailResponse(thumbPath) : null;
    }
}
