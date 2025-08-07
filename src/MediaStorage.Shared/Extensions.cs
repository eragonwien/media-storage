namespace MediaStorage.Shared;

using System.IO;
using System.Text.Json;

public static class Extensions
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tiff", ".tif", ".svg", ".webp", ".ico", ".psd", ".ai", ".eps"
    };

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".avi", ".mp4", ".wmv", ".flv", ".mkv", ".mov", ".mpeg", ".mpg", ".3gp", ".webm", ".vob", ".m4v"
    };

    private static readonly JsonSerializerOptions JsonDeserializationOptions = new()
    {
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    public static T? Deserialize<T>(this string json)
    {
        return JsonSerializer.Deserialize<T>(json, JsonDeserializationOptions);
    }

    public static string GetContentType(this string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        // Document Types
        ".doc" => "application/msword",  // Microsoft Word Document
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document", // Microsoft Word Open XML Document
        ".pdf" => "application/pdf", // Portable Document Format
        ".xls" => "application/vnd.ms-excel", // Microsoft Excel Spreadsheet
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", // Microsoft Excel Open XML Spreadsheet
        ".ppt" => "application/vnd.ms-powerpoint", // Microsoft PowerPoint Presentation
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation", // Microsoft PowerPoint Open XML Presentation
        ".txt" => "text/plain", // Plain Text File
        ".rtf" => "application/rtf", // Rich Text Format
        ".xml" => "application/xml", // XML File
        ".csv" => "text/csv", // Comma-Separated Values
        ".odt" => "application/vnd.oasis.opendocument.text", // OpenDocument Text Document
        ".ods" => "application/vnd.oasis.opendocument.spreadsheet", // OpenDocument Spreadsheet
        ".odp" => "application/vnd.oasis.opendocument.presentation", // OpenDocument Presentation
        ".pages" => "application/vnd.apple.pages", // Apple Pages Document
        ".numbers" => "application/vnd.apple.numbers", // Apple Numbers Spreadsheet
        ".key" => "application/vnd.apple.keynote", // Apple Keynote Presentation

        // Image Types
        ".jpg" => "image/jpeg",    // JPEG Image
        ".jpeg" => "image/jpeg",   // JPEG Image
        ".png" => "image/png",    // Portable Network Graphics
        ".gif" => "image/gif",    // Graphics Interchange Format
        ".bmp" => "image/bmp",    // Bitmap Image
        ".tiff" => "image/tiff",   // Tagged Image File Format
        ".tif" => "image/tiff",    // Tagged Image File Format
        ".svg" => "image/svg+xml",    // Scalable Vector Graphics
        ".webp" => "image/webp",   // WebP Image
        ".ico" => "image/x-icon",    // Icon File
        ".psd" => "image/vnd.adobe.photoshop",    // Adobe Photoshop Document
        ".ai" => "application/postscript",     // Adobe Illustrator Artwork
        ".eps" => "application/postscript",    // Encapsulated PostScript

        // Audio Types
        ".mp3" => "audio/mpeg",    // MP3 Audio
        ".wav" => "audio/wav",    // Waveform Audio File Format
        ".wma" => "audio/x-ms-wma",    // Windows Media Audio
        ".m4a" => "audio/mp4",    // MPEG-4 Audio
        ".aac" => "audio/aac",    // Advanced Audio Coding
        ".flac" => "audio/flac",   // Free Lossless Audio Codec
        ".ogg" => "audio/ogg",   // Ogg Vorbis Audio
        ".aiff" => "audio/aiff",  // Audio Interchange File Format
        ".mid" => "audio/midi",   // MIDI File
        ".midi" => "audio/midi",  // MIDI File

        // Video Types
        ".avi" => "video/x-msvideo",   // Audio Video Interleave
        ".mp4" => "video/mp4",   // MPEG-4 Video
        ".wmv" => "video/x-ms-wmv",   // Windows Media Video
        ".flv" => "video/x-flv",   // Flash Video
        ".mkv" => "video/x-matroska",   // Matroska Video
        ".mov" => "video/quicktime",   // Apple QuickTime Movie
        ".mpeg" => "video/mpeg",  // MPEG Video
        ".mpg" => "video/mpeg",   // MPEG Video
        ".3gp" => "video/3gpp",   // 3GPP Multimedia File
        ".webm" => "video/webm",  // WebM Video
        ".vob" => "video/dvd",   // DVD Video Object
        ".m4v" => "video/x-m4v",   // iTunes Video File

        // Other Types
        _ => "application/octet-stream",        // Default for unknown file types
    };

    public static bool IsImage(this string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();

        return ImageExtensions.Contains(extension);
    }

    public static bool IsVideo(this string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();

        return VideoExtensions.Contains(extension);
    }
}
