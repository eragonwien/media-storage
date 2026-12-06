using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Web.Infrastructure;

namespace MediaStorage.Web.Features.Admin;

public sealed record GetDashboardStatsQuery : IQuery<DashboardStatsDto>;

public sealed record GetUsersQuery : IQuery<List<UserSummaryDto>>;

public sealed record GetMediaFeedQuery(
    string? UserEmail,
    int Page,
    int PageSize,
    string? FilterType,
    string? SearchQuery) : IQuery<List<MediaItemDto>>;

public sealed record GetCurrentUserQuery : IQuery<CurrentUserDto>;

public sealed class GetDashboardStatsQueryHandler(
    IMediaStorageApiClient apiClient) : IQueryHandler<GetDashboardStatsQuery, DashboardStatsDto>
{
    public async Task<DashboardStatsDto> HandleAsync(GetDashboardStatsQuery query, CancellationToken ct = default)
    {
        return await apiClient.GetFromJsonAsync<DashboardStatsDto>("/api/admin/stats", ct)
            ?? new DashboardStatsDto();
    }
}

public sealed class GetUsersQueryHandler(
    IMediaStorageApiClient apiClient) : IQueryHandler<GetUsersQuery, List<UserSummaryDto>>
{
    public async Task<List<UserSummaryDto>> HandleAsync(GetUsersQuery query, CancellationToken ct = default)
    {
        return await apiClient.GetFromJsonAsync<List<UserSummaryDto>>("/api/admin/users", ct)
            ?? new List<UserSummaryDto>();
    }
}

public sealed class GetMediaFeedQueryHandler(
    IMediaStorageApiClient apiClient) : IQueryHandler<GetMediaFeedQuery, List<MediaItemDto>>
{
    public async Task<List<MediaItemDto>> HandleAsync(GetMediaFeedQuery query, CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"page={query.Page}",
            $"pageSize={query.PageSize}"
        };

        if (!string.IsNullOrWhiteSpace(query.UserEmail))
        {
            queryParams.Add($"userEmail={Uri.EscapeDataString(query.UserEmail)}");
        }
        if (!string.IsNullOrWhiteSpace(query.FilterType))
        {
            queryParams.Add($"filterType={Uri.EscapeDataString(query.FilterType)}");
        }
        if (!string.IsNullOrWhiteSpace(query.SearchQuery))
        {
            queryParams.Add($"searchQuery={Uri.EscapeDataString(query.SearchQuery)}");
        }

        var url = $"/api/admin/media?{string.Join("&", queryParams)}";
        return await apiClient.GetFromJsonAsync<List<MediaItemDto>>(url, ct)
            ?? new List<MediaItemDto>();
    }
}

public sealed class GetCurrentUserQueryHandler(
    IMediaStorageApiClient apiClient) : IQueryHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public async Task<CurrentUserDto> HandleAsync(GetCurrentUserQuery query, CancellationToken ct = default)
    {
        return await apiClient.GetFromJsonAsync<CurrentUserDto>("/api/admin/me", ct)
            ?? new CurrentUserDto();
    }
}
