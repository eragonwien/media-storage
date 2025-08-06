namespace MediaStorage.Shared.Features.Uploads.GetUploads;

using MediaStorage.Shared.Common.Enums;

public sealed record GetUploadsResponseItem(int Id, Guid Guid, string Name, double Size, UploadState State, int? MediaFileId);
