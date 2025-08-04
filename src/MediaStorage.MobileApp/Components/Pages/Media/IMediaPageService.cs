namespace MediaStorage.MobileApp.Components.Pages.Media;

using MediaStorage.Shared.Features.Uploads.GetUploads;

internal interface IMediaPageService
{
    public Task<List<GetUploadsResponseItem>> GetUploadsAsync(CancellationToken cancellationToken = default);

    public Task<byte[]> GetThumbnailBytesAsync(Guid uploadGuid, CancellationToken cancellationToken = default);
}
