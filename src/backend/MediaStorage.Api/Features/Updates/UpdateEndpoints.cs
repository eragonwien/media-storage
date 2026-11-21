using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MediaStorage.Api.Features.Updates;

public static class UpdateEndpoints
{
    public static IEndpointRouteBuilder MapUpdateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/system/update");

        group.MapGet("/check", async (IVelopackUpdateService updateService, CancellationToken ct) =>
        {
            var result = await updateService.CheckForUpdatesAsync(ct);
            return Results.Ok(result);
        });

        group.MapPost("/apply", async (IVelopackUpdateService updateService, CancellationToken ct) =>
        {
            var applied = await updateService.DownloadAndApplyUpdateAsync(ct);
            if (applied)
            {
                return Results.Ok(new { status = "restarting", message = "Update applied. Service is restarting..." });
            }
            return Results.BadRequest(new { status = "failed", message = "No update available or application failed." });
        });

        return endpoints;
    }
}
