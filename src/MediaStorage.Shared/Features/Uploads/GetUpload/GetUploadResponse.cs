namespace MediaStorage.Shared.Features.Uploads.GetUpload;
using MediaStorage.Shared.Common.Enums;

public sealed record GetUploadResponse(int Id, Guid Guid, string Name, double Size, UploadState State, GetUploadResponseCategory Category, GetUploadResponseMediaFile? MediaFile);

public sealed record GetUploadResponseCategory(int Id, CategoryType Type);

public sealed record GetUploadResponseMediaFile(int Id, string FileName, string ContentType);
