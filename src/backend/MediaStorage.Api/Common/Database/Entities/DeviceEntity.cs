namespace MediaStorage.Api.Common.Database.Entities;

public class DeviceEntity
{
    public required string DeviceId { get; set; }
    public required string UserId { get; set; }
    public required string DeviceName { get; set; }
    public long LastSeenUtc { get; set; }

    public UserEntity? User { get; set; }
    public ICollection<MediaEntity> MediaFiles { get; set; } = new List<MediaEntity>();
}
