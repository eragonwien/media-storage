namespace MediaStorage.Shared.Features.Uploads.GetUploads;

public sealed record GetUploadsRequest(int Skip = 0, int Limit = 20);
