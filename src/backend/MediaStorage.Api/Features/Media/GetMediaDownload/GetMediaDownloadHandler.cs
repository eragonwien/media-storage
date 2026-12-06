using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetMediaDownload;

public sealed class GetMediaDownloadHandler(
    IMediaFeedRepository repository,
    IStorageManager storage,
    IValidator<GetMediaDownloadQuery> validator) : IQueryHandler<GetMediaDownloadQuery, GetMediaDownloadResponse?>
{
    public async Task<GetMediaDownloadResponse?> HandleAsync(GetMediaDownloadQuery query, CancellationToken ct = default)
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

        var fullPath = storage.GetAbsolutePath(media.RelativeStoragePath);
        return File.Exists(fullPath)
            ? new GetMediaDownloadResponse(fullPath, media.MimeType, media.FileName)
            : null;
    }
}
