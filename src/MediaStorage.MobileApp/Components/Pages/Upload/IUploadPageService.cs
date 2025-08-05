namespace MediaStorage.MobileApp.Components.Pages.Upload;

using MediaStorage.Shared.Features.Uploads.GetUploads;
using Microsoft.AspNetCore.Components.Forms;

internal interface IUploadPageService
{
    public Task UploadFileAsync(IBrowserFile file, CancellationToken cancellationToken = default);

    public Task<List<GetUploadsResponseItem>> GetRecentUploadsAsync(CancellationToken cancellationToken = default);

    public Task<byte[]> GetThumbnailBytesAsync(Guid uploadGuid, CancellationToken cancellationToken = default);

    public string GetThumbnailUrl(Guid uploadGuid);
}
