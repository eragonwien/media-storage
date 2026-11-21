using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Webp;
using MediaStorage.Api.Common.Storage;

namespace MediaStorage.Api.Common.Imaging;

public class ThumbnailService : IThumbnailService
{
    private readonly IStorageManager _storage;
    private readonly ILogger<ThumbnailService> _logger;

    public ThumbnailService(IStorageManager storage, ILogger<ThumbnailService> logger)
    {
        _storage = storage;
        _logger = logger;
    }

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
            return null;
        }

        try
        {
            var targetDir = Path.GetDirectoryName(targetThumbnailPath);
            if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            using var image = await Image.LoadAsync(sourceFilePath, ct);
            var origWidth = image.Width;
            var origHeight = image.Height;

            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(targetSize, targetSize),
                Mode = ResizeMode.Max
            }));

            var encoder = new WebpEncoder
            {
                Quality = 75
            };

            await image.SaveAsync(targetThumbnailPath, encoder, ct);

            return new ThumbnailResult(
                ThumbnailPath: targetThumbnailPath,
                ThumbnailRelativePath: _storage.GetRelativePath(targetThumbnailPath),
                Width: origWidth,
                Height: origHeight
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate thumbnail for {SourcePath}", sourceFilePath);
            return null;
        }
    }
}
