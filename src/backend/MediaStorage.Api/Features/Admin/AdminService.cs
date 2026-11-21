using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Database.Entities;
using MediaStorage.Api.Common.Storage;

namespace MediaStorage.Api.Features.Admin;

public class AdminService : IAdminService
{
    private readonly MediaStorageDbContext _dbContext;
    private readonly IStorageManager _storageManager;
    private readonly IConfiguration _configuration;
    private static readonly string[] Palette = new[]
    {
        "#3B82F6", "#10B981", "#F59E0B", "#EF4444", "#8B5CF6", 
        "#EC4899", "#14B8A6", "#6366F1", "#84CC16", "#F97316"
    };

    public AdminService(
        MediaStorageDbContext dbContext,
        IStorageManager storageManager,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _storageManager = storageManager;
        _configuration = configuration;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        var (totalBytes, freeBytes) = _storageManager.GetStorageCapacity();
        var usedBytes = totalBytes - freeBytes;

        var totalMedia = await _dbContext.MediaFiles.CountAsync(ct);
        var mediaTotalSize = await _dbContext.MediaFiles.SumAsync(m => (long?)m.FileSize, ct) ?? 0L;
        var totalUsers = await _dbContext.Users.CountAsync(ct);
        var totalDevices = await _dbContext.Devices.CountAsync(ct);

        // Per-user breakdown
        var userAggs = await _dbContext.MediaFiles
            .GroupBy(m => m.UserEmail)
            .Select(g => new
            {
                UserEmail = g.Key,
                Count = g.Count(),
                TotalBytes = g.Sum(x => x.FileSize)
            })
            .OrderByDescending(x => x.TotalBytes)
            .ToListAsync(ct);

        var usersInfo = await _dbContext.Users
            .AsNoTracking()
            .ToDictionaryAsync(u => u.Email.ToLowerInvariant(), u => u.DisplayName ?? u.Email, ct);

        var slices = new List<UserStorageSlice>();
        for (int i = 0; i < userAggs.Count; i++)
        {
            var agg = userAggs[i];
            var emailLower = agg.UserEmail.ToLowerInvariant();
            usersInfo.TryGetValue(emailLower, out var displayName);

            var pct = mediaTotalSize > 0 
                ? Math.Round((double)agg.TotalBytes / mediaTotalSize * 100, 1) 
                : 0.0;

            slices.Add(new UserStorageSlice
            {
                UserEmail = agg.UserEmail,
                DisplayName = displayName ?? agg.UserEmail,
                TotalSizeBytes = agg.TotalBytes,
                FileCount = agg.Count,
                PercentageOfMedia = pct,
                ColorHex = Palette[i % Palette.Length]
            });
        }

        // Devices
        var devicesList = await _dbContext.Devices
            .Include(d => d.User)
            .Include(d => d.MediaFiles)
            .OrderByDescending(d => d.LastSeenUtc)
            .Take(20)
            .Select(d => new DeviceSyncInfo
            {
                DeviceId = d.DeviceId,
                DeviceName = d.DeviceName,
                UserEmail = d.User != null ? d.User.Email : "Unknown",
                LastSeenUtc = d.LastSeenUtc,
                SyncedMediaCount = d.MediaFiles.Count
            })
            .ToListAsync(ct);

        return new DashboardStats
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

    public async Task<List<UserEntity>> GetUsersAsync(CancellationToken ct = default)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync(ct);
    }

    public async Task<List<MediaEntity>> GetMediaFeedAsync(
        string? userEmail,
        int page,
        int pageSize,
        string? filterType,
        string? searchQuery,
        CancellationToken ct = default)
    {
        var query = _dbContext.MediaFiles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(userEmail))
        {
            var emailLower = userEmail.Trim().ToLowerInvariant();
            query = query.Where(m => m.UserEmail.ToLower() == emailLower);
        }

        if (!string.IsNullOrWhiteSpace(filterType))
        {
            if (filterType.Equals("photos", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(m => m.MimeType.StartsWith("image/"));
            }
            else if (filterType.Equals("videos", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(m => m.MimeType.StartsWith("video/"));
            }
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var search = searchQuery.Trim().ToLower();
            query = query.Where(m => m.FileName.ToLower().Contains(search) || m.ContentHash.ToLower().Contains(search));
        }

        var skip = Math.Max(0, page - 1) * pageSize;

        return await query
            .OrderByDescending(m => m.CreationDateUtc)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(ct);
    }

    public async Task<MediaEntity?> GetMediaByIdAsync(string mediaId, CancellationToken ct = default)
    {
        return await _dbContext.MediaFiles
            .AsNoTracking()
            .Include(m => m.User)
            .Include(m => m.Device)
            .FirstOrDefaultAsync(m => m.Id == mediaId, ct);
    }

    public bool IsAdmin(ClaimsPrincipal? principal)
    {
        if (principal == null || !principal.Identity?.IsAuthenticated == true)
        {
            return false;
        }

        var email = GetUserEmail(principal);
        if (string.IsNullOrWhiteSpace(email)) return false;

        var configuredAdmins = _configuration.GetSection("Security:AdminEmails").Get<string[]>() ?? Array.Empty<string>();
        if (configuredAdmins.Length == 0)
        {
            // If no admin emails configured, allow any authenticated user to be admin for self-hosted ease
            return true;
        }

        return configuredAdmins.Any(a => string.Equals(a, email, StringComparison.OrdinalIgnoreCase));
    }

    public string? GetUserEmail(ClaimsPrincipal? principal)
    {
        return principal?.FindFirst(ClaimTypes.Email)?.Value
            ?? principal?.FindFirst("email")?.Value
            ?? principal?.Identity?.Name;
    }
}
