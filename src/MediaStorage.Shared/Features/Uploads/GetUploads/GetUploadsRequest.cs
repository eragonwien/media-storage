namespace MediaStorage.Shared.Features.Uploads.GetUploads;

public sealed record GetUploadsRequest(int? StartId, int? Limit);
