namespace MediaStorage.Shared.Features.Uploads.GetUploads;

using MediaStorage.Shared.Common.Enums;

public sealed record GetUploadsResponseItem(int Id, Guid Guid, string Name, double Size, UploadState State, GetUploadsResponseItemCategory Category, GetUploadsResponseItemMediaFile? MediaFile);

public sealed record GetUploadsResponseItemCategory(int Id, CategoryType Type);

public sealed record GetUploadsResponseItemMediaFile(int Id, string FileName, string ContentType);
