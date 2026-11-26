using MediaStorage.Api.Common.Storage;
using SkiaSharp;
using FFMpegCore;
using System.Drawing;

namespace MediaStorage.Api.Common.Imaging;

public class ThumbnailService(IStorageManager storage, ILogger<ThumbnailService> logger) : IThumbnailService
{
    private readonly IStorageManager _storage = storage;
    private readonly ILogger<ThumbnailService> _logger = logger;

    public async Task<ThumbnailResult?> GenerateThumbnailAsync(
        string sourceFilePath,
        string targetThumbnailPath,
        string mimeType,
        int targetSize = 256,
        CancellationToken ct = default)
    {
        if (!File.Exists(sourceFilePath))
        {
            _logger.LogWarning("Source file {SourcePath} does not exist for thumbnail generation", sourceFilePath);
            return null;
        }

        if (!mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return await GenerateImageThumbnailAsync(sourceFilePath, targetThumbnailPath, targetSize, ct);
        }

        if (!mimeType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
        {
            return await GenerateVideoThumbnailAsync(sourceFilePath, targetThumbnailPath, targetSize, ct);
        }

        return null;
    }

    private async Task<ThumbnailResult?> GenerateImageThumbnailAsync(string sourceFilePath, string targetThumbnailPath, int targetSize, CancellationToken ct = default)
    {
        try
        {
            var targetDir = Path.GetDirectoryName(targetThumbnailPath);
            if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            using var stream = File.OpenRead(sourceFilePath);
            using var original = SKBitmap.Decode(stream);

            if (original == null)
            {
                _logger.LogWarning("Failed to decode image {SourcePath} for thumbnail generation", sourceFilePath);
                return null;
            }

            // Calculate aspect ratio
            float ratioX = (float)targetSize / original.Width;
            float ratioY = (float)targetSize / original.Height;
            float ratio = Math.Min(ratioX, ratioY);

            int newWidth = (int)(original.Width * ratio);
            int newHeight = (int)(original.Height * ratio);

            using var resized = original.Resize(
                new SKImageInfo(newWidth, newHeight),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

            var thumbnailImage = SKImage.FromBitmap(resized);
            var data = thumbnailImage.Encode(SKEncodedImageFormat.Webp, 80);

            using var targetStream = File.OpenWrite(targetThumbnailPath);
            data.SaveTo(targetStream);

            return new ThumbnailResult(
                ThumbnailPath: targetThumbnailPath,
                ThumbnailRelativePath: _storage.GetRelativePath(targetThumbnailPath),
                OriginalWidth: original.Width,
                OriginalHeight: original.Height
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate thumbnail for image in{SourcePath}", sourceFilePath);
            return null;
        }
    }

    private async Task<ThumbnailResult?> GenerateVideoThumbnailAsync(string sourceFilePath, string targetThumbnailPath, int targetSize, CancellationToken ct = default)
    {
        try
        {
            var targetDir = Path.GetDirectoryName(targetThumbnailPath);
            if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            // Captures 1 frame at the specified timestamp
            var thumbnailImage = await FFMpeg.Snapshot(sourceFilePath, targetThumbnailPath, new Size(targetSize, targetSize), TimeSpan.FromSeconds(1))
                .ProcessAsynchronously(true, cancellationToken: ct);

            return new ThumbnailResult(
                ThumbnailPath: targetThumbnailPath,
                ThumbnailRelativePath: _storage.GetRelativePath(targetThumbnailPath),
                OriginalWidth: targetSize,
                OriginalHeight: targetSize
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate thumbnail for video in{SourcePath}", sourceFilePath);
            return null;
        }
    }
}
