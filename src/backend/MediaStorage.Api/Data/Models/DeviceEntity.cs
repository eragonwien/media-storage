namespace MediaStorage.Api.Data.Models;

public class DeviceEntity
{
    public required string DeviceId { get; set; }
    public required string UserId { get; set; }
    public required string DeviceName { get; set; }
    public long LastSeenUtc { get; set; }
}
