using MediaStorage.Api.Features.Updates.ApplyUpdate;
using MediaStorage.Api.Features.Updates.CheckForUpdates;

namespace MediaStorage.Api.Features.Updates;

public static class UpdateEndpoints
{
    public static IEndpointRouteBuilder MapUpdateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/system/update");

        group.MapCheckForUpdatesEndpoint();
        group.MapApplyUpdateEndpoint();

        return endpoints;
    }
}
