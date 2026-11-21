using System.Security.Claims;
using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Features.Admin;

public class DashboardStats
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

    public List<UserStorageSlice> UserSlices { get; set; } = new();
    public List<DeviceSyncInfo> Devices { get; set; } = new();
}

public class UserStorageSlice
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

public class DeviceSyncInfo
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

public interface IAdminService
{
    Task<DashboardStats> GetDashboardStatsAsync(CancellationToken ct = default);
    Task<List<UserEntity>> GetUsersAsync(CancellationToken ct = default);
    Task<List<MediaEntity>> GetMediaFeedAsync(
        string? userEmail,
        int page,
        int pageSize,
        string? filterType,
        string? searchQuery,
        CancellationToken ct = default);
    Task<MediaEntity?> GetMediaByIdAsync(string mediaId, CancellationToken ct = default);
    bool IsAdmin(ClaimsPrincipal? principal);
    string? GetUserEmail(ClaimsPrincipal? principal);
}
