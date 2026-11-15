namespace MediaStorage.Api.Common.Database.Entities;

public class MediaEntity
{
    public required string Id { get; set; }
    public required string UserId { get; set; }
    public required string UserEmail { get; set; }
    public required string ContentHash { get; set; }
    public required string FileName { get; set; }
    public required string MimeType { get; set; }
    public long FileSize { get; set; }
    public long CreationDateUtc { get; set; }
    public long UploadedDateUtc { get; set; }
    public required string RelativeStoragePath { get; set; }
    public string? ThumbnailPath { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public long? DurationMs { get; set; }
    public required string DeviceId { get; set; }
    public string? OriginalFolderPath { get; set; }

    public UserEntity? User { get; set; }
    public DeviceEntity? Device { get; set; }
}
