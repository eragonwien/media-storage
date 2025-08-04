namespace MediaStorage.MobileApp.Components.Pages.Media;

using MediaStorage.Shared.Features.Uploads.GetUploads;

internal interface IMediaPageService
{
    public Task<List<GetUploadsResponseItem>> GetUploadsAsync(int skip, int limit, CancellationToken cancellationToken = default);

    public Task<int> GetTotalUploadsCountAsync(CancellationToken cancellationToken = default);

    public Task<byte[]> GetThumbnailBytesAsync(Guid uploadGuid, CancellationToken cancellationToken = default);
}
