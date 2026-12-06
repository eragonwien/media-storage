namespace MediaStorage.Shared.Contracts.Admin;

public sealed class DashboardStatsDto
{
    public long TotalDiskCapacityBytes { get; set; }
    public long FreeDiskCapacityBytes { get; set; }
    public long UsedDiskCapacityBytes { get; set; }
    public long MediaTotalSizeBytes { get; set; }
    public int TotalMediaCount { get; set; }
    public int TotalUsersCount { get; set; }
    public int TotalDevicesCount { get; set; }

    public double UsedPercent => TotalDiskCapacityBytes > 0
        ? Math.Round((double)UsedDiskCapacityBytes / TotalDiskCapacityBytes * 100, 1)
        : 0;

    public List<UserStorageSliceDto> UserSlices { get; set; } = new();
    public List<DeviceSyncInfoDto> Devices { get; set; } = new();
}

public sealed class UserStorageSliceDto
{
    public required string UserEmail { get; set; }
    public string? DisplayName { get; set; }
    public long TotalSizeBytes { get; set; }
    public int FileCount { get; set; }
    public double PercentageOfMedia { get; set; }
    public string ColorHex { get; set; } = "#3B82F6";

    public string FormattedSize => FormatBytes(TotalSizeBytes);

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
    }
}

public sealed class DeviceSyncInfoDto
{
    public required string DeviceId { get; set; }
    public required string DeviceName { get; set; }
    public required string UserEmail { get; set; }
    public long LastSeenUtc { get; set; }
    public int SyncedMediaCount { get; set; }

    public string FormattedLastSeen
    {
        get
        {
            if (LastSeenUtc <= 0) return "Never";
            var dt = DateTimeOffset.FromUnixTimeMilliseconds(LastSeenUtc);
            var span = DateTimeOffset.UtcNow - dt;
            if (span.TotalMinutes < 2) return "Just now";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
            return dt.ToLocalTime().ToString("MMM dd, yyyy");
        }
    }
}

public sealed class UserSummaryDto
{
    public required string UserId { get; set; }
    public required string Email { get; set; }
    public string? DisplayName { get; set; }
    public string? PictureUrl { get; set; }
    public long CreatedAtUtc { get; set; }
    public long LastLoginUtc { get; set; }
}

public sealed class MediaItemDto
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
    public string? DeviceName { get; set; }
    public string? OriginalFolderPath { get; set; }
}

public sealed class CurrentUserDto
{
    public string? Email { get; set; }
    public string? DisplayName { get; set; }
    public bool IsAdmin { get; set; }
}
