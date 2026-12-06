using MediaStorage.Api.Common.Updates;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Updates.ApplyUpdate;

public sealed class ApplyUpdateHandler(
    IVelopackUpdateService updateService) : ICommandHandler<ApplyUpdateCommand, ApplyUpdateResponse>
{
    public async Task<ApplyUpdateResponse> HandleAsync(ApplyUpdateCommand command, CancellationToken ct = default)
    {
        var applied = await updateService.DownloadAndApplyUpdateAsync(ct);
        return applied
            ? new ApplyUpdateResponse(true, "restarting", "Update applied. Service is restarting...")
            : new ApplyUpdateResponse(false, "failed", "No update available or application failed.");
    }
}
