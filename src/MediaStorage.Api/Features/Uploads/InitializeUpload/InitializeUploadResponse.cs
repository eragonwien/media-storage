namespace MediaStorage.Api.Features.Uploads.InitializeUpload;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Common.Enums;

public sealed class InitializeUploadResponse(Upload upload)
{
    public int Id { get; } = upload.Id;

    public Guid Guid { get; } = upload.Guid;

    public string Name { get; } = upload.FileName;

    public double Size { get; } = upload.Size;

    public UploadState State { get; } = upload.State;

    public InitializeUploadResponseCategory Category { get; } = new InitializeUploadResponseCategory(upload.Category!);

    public sealed class InitializeUploadResponseCategory(Category category)
    {
        public int Id { get; } = category.Id;

        public CategoryType Type { get; } = category.Type;
    }
}
