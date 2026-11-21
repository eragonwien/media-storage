namespace MediaStorage.Api.Common.Imaging;

public record ThumbnailResult(string ThumbnailPath, string ThumbnailRelativePath, int Width, int Height);

public interface IThumbnailService
{
    Task<ThumbnailResult?> GenerateThumbnailAsync(
        string sourceFilePath,
        string targetThumbnailPath,
        string mimeType,
        int targetSize = 256,
        CancellationToken ct = default);
}
