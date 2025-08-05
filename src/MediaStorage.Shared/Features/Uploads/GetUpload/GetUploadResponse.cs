namespace MediaStorage.Shared.Features.Uploads.GetUpload;
using MediaStorage.Shared.Common.Enums;

public sealed record GetUploadResponse(int Id, Guid Guid, string Name, double Size, UploadState State);
