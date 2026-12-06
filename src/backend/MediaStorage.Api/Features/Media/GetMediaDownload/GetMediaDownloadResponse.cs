namespace MediaStorage.Api.Features.Media.GetMediaDownload;

public sealed record GetMediaDownloadResponse(string FilePath, string MimeType, string FileName);
