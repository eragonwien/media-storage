using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Updates.ApplyUpdate;

public static class ApplyUpdateEndpoint
{
    public static RouteGroupBuilder MapApplyUpdateEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("/apply", async (IDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync<ApplyUpdateCommand, ApplyUpdateResponse>(
                new ApplyUpdateCommand(), ct);

            return result.Success
                ? Results.Ok(new { status = result.Status, message = result.Message })
                : Results.BadRequest(new { status = result.Status, message = result.Message });
        });

        return group;
    }
}
