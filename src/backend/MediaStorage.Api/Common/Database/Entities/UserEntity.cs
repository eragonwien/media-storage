namespace MediaStorage.Api.Common.Database.Entities;

public class UserEntity
{
    public required string UserId { get; set; }
    public required string Email { get; set; }
    public string? DisplayName { get; set; }
    public string? PictureUrl { get; set; }
    public long CreatedAtUtc { get; set; }
    public long LastLoginUtc { get; set; }

    public ICollection<DeviceEntity> Devices { get; set; } = new List<DeviceEntity>();
    public ICollection<MediaEntity> MediaFiles { get; set; } = new List<MediaEntity>();
}
