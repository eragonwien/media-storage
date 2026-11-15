namespace MediaStorage.Api.Data.Models;

public class UserEntity
{
    public required string UserId { get; set; }
    public required string Email { get; set; }
    public string? DisplayName { get; set; }
    public string? PictureUrl { get; set; }
    public long CreatedAtUtc { get; set; }
    public long LastLoginUtc { get; set; }
}
