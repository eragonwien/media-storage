namespace MediaStorage.Api.Features.MediaFiles.GetMediaFiles;

public sealed record GetMediaFilesRequest(int Skip = 0, int Limit = 20);

