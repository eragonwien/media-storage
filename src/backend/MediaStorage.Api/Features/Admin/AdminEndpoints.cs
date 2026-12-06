using MediaStorage.Api.Features.Admin.GetCurrentUser;
using MediaStorage.Api.Features.Admin.GetDashboardStats;
using MediaStorage.Api.Features.Admin.GetMediaById;
using MediaStorage.Api.Features.Admin.GetMediaFeed;
using MediaStorage.Api.Features.Admin.GetUsers;

namespace MediaStorage.Api.Features.Admin;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin")
            .RequireAuthorization();

        group.MapGetCurrentUserEndpoint();
        group.MapGetDashboardStatsEndpoint();
        group.MapGetUsersEndpoint();
        group.MapGetMediaFeedEndpoint();
        group.MapGetMediaByIdEndpoint();

        return endpoints;
    }
}
