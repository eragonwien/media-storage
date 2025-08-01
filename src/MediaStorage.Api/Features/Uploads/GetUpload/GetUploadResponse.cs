namespace MediaStorage.Api.Features.Uploads.GetUpload;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Common.Enums;

public sealed class GetUploadResponse(Upload upload)
{
    public int Id { get; } = upload.Id;

    public Guid Guid { get; } = upload.Guid;

    public string Name { get; } = upload.FileName;

    public double Size { get; } = upload.Size;

    public UploadState State { get; } = upload.State;

    public GetUploadResponseCategory Category { get; } = new GetUploadResponseCategory(upload.Category!);

    public GetUploadResponseMediaFile? MediaFile { get; } = upload.MediaFile != null ? new GetUploadResponseMediaFile(upload.MediaFile) : null;

    public sealed class GetUploadResponseCategory(Category category)
    {
        public int Id { get; } = category.Id;

        public CategoryType Type { get; } = category.Type;
    }

    public sealed class GetUploadResponseMediaFile(MediaFile mediaFile)
    {
        public int Id { get; } = mediaFile.Id;
        public string FileName { get; } = mediaFile.FileName;
        public string ContentType { get; } = mediaFile.ContentType;
    }
}
