namespace MediaStorage.Shared.Features.Uploads.CreateUpload;
using MediaStorage.Shared.Common.Enums;

public sealed record CreateUploadResponse(int Id, Guid Guid, string Name, double Size, UploadState State, CreateUploadResponseCategory Category);

public sealed record CreateUploadResponseCategory(int Id, CategoryType Type);
