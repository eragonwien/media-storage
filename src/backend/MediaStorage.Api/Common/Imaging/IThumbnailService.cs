namespace MediaStorage.Api.Common.Imaging;

public record ThumbnailResult(string ThumbnailPath, string ThumbnailRelativePath, int OriginalWidth, int OriginalHeight);

public interface IThumbnailService
{
    Task<ThumbnailResult?> GenerateThumbnailAsync(
        string sourceFilePath,
        string targetThumbnailPath,
        string mimeType,
        int targetSize = 256,
        CancellationToken ct = default);
}
