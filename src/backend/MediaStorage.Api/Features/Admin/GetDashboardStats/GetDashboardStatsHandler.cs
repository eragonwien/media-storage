using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetDashboardStats;

public sealed class GetDashboardStatsHandler(
    MediaStorageDbContext dbContext,
    IStorageManager storageManager) : IQueryHandler<GetDashboardStatsQuery, DashboardStatsDto>
{
    private static readonly string[] Palette =
    {
        "#3B82F6", "#10B981", "#F59E0B", "#EF4444", "#8B5CF6",
        "#EC4899", "#14B8A6", "#6366F1", "#84CC16", "#F97316"
    };

    public async Task<DashboardStatsDto> HandleAsync(GetDashboardStatsQuery query, CancellationToken ct = default)
    {
        var (totalBytes, freeBytes) = storageManager.GetStorageCapacity();
        var usedBytes = totalBytes - freeBytes;

        var totalMedia = await dbContext.MediaFiles.CountAsync(ct);
        var mediaTotalSize = await dbContext.MediaFiles.SumAsync(m => (long?)m.FileSize, ct) ?? 0L;
        var totalUsers = await dbContext.Users.CountAsync(ct);
        var totalDevices = await dbContext.Devices.CountAsync(ct);

        var userAggs = await dbContext.MediaFiles
            .GroupBy(m => m.UserEmail)
            .Select(g => new
            {
                UserEmail = g.Key,
                Count = g.Count(),
                TotalBytes = g.Sum(x => x.FileSize)
            })
            .OrderByDescending(x => x.TotalBytes)
            .ToListAsync(ct);

        var usersInfo = await dbContext.Users
            .AsNoTracking()
            .ToDictionaryAsync(u => u.Email.ToLowerInvariant(), u => u.DisplayName ?? u.Email, ct);

        var slices = new List<UserStorageSliceDto>(userAggs.Count);
        for (int i = 0; i < userAggs.Count; i++)
        {
            var agg = userAggs[i];
            usersInfo.TryGetValue(agg.UserEmail.ToLowerInvariant(), out var displayName);

            var pct = mediaTotalSize > 0
                ? Math.Round((double)agg.TotalBytes / mediaTotalSize * 100, 1)
                : 0.0;

            slices.Add(new UserStorageSliceDto
            {
                UserEmail = agg.UserEmail,
                DisplayName = displayName ?? agg.UserEmail,
                TotalSizeBytes = agg.TotalBytes,
                FileCount = agg.Count,
                PercentageOfMedia = pct,
                ColorHex = Palette[i % Palette.Length]
            });
        }

        var devicesList = await dbContext.Devices
            .Include(d => d.User)
            .Include(d => d.MediaFiles)
            .OrderByDescending(d => d.LastSeenUtc)
            .Take(20)
            .Select(d => new DeviceSyncInfoDto
            {
                DeviceId = d.DeviceId,
                DeviceName = d.DeviceName,
                UserEmail = d.User != null ? d.User.Email : "Unknown",
                LastSeenUtc = d.LastSeenUtc,
                SyncedMediaCount = d.MediaFiles.Count
            })
            .ToListAsync(ct);

        return new DashboardStatsDto
        {
            TotalDiskCapacityBytes = totalBytes,
            FreeDiskCapacityBytes = freeBytes,
            UsedDiskCapacityBytes = usedBytes,
            MediaTotalSizeBytes = mediaTotalSize,
            TotalMediaCount = totalMedia,
            TotalUsersCount = totalUsers,
            TotalDevicesCount = totalDevices,
            UserSlices = slices,
            Devices = devicesList
        };
    }
}
