namespace MediaStorage.MobileApp.Components.Pages.Media;

using MediaStorage.Shared.Features.Uploads.GetMediaFiles;

internal interface IMediaPageService
{
    public Task<List<GetMediaFilesResponseItem>> GetMediaFilesAsync(int skip, int limit, CancellationToken cancellationToken = default);

    public Task<int> GetTotalUploadCountAsync(CancellationToken cancellationToken = default);

    public Task<byte[]> GetThumbnailBytesAsync(int id, CancellationToken cancellationToken = default);

    public Task<byte[]> GetMediaFileBytesAsync(int id, CancellationToken cancellationToken = default);
}
