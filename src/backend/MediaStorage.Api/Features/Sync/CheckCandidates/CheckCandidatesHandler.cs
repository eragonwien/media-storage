using MediaStorage.Api.Common.Database.Repositories;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Sync.CheckCandidates;

public sealed class CheckCandidatesHandler(
    ISyncRepository repository,
    IValidator<CheckCandidatesCommand> validator) : ICommandHandler<CheckCandidatesCommand, CheckCandidatesResponse>
{
    public async Task<CheckCandidatesResponse> HandleAsync(CheckCandidatesCommand command, CancellationToken ct = default)
    {
        var validation = validator.Validate(command);
        if (!validation.IsValid)
        {
            throw new ArgumentException(validation.ErrorMessage);
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await repository.EnsureUserAndDeviceAsync(
            command.Identity.UserId,
            command.Identity.Email,
            command.Identity.DisplayName,
            command.Identity.PictureUrl,
            command.Request.DeviceId,
            now,
            ct);

        var candidateHashes = command.Request.Candidates.Select(c => c.ContentHash).Distinct().ToList();
        var existingHashes = await repository.GetExistingHashesForUserAsync(
            command.Identity.UserId,
            candidateHashes,
            ct);

        var response = new CheckCandidatesResponse();
        foreach (var candidate in command.Request.Candidates)
        {
            bool exists = existingHashes.TryGetValue(candidate.ContentHash, out var existingId);
            response.Results.Add(new CandidateCheckResult
            {
                ClientItemId = candidate.ClientItemId,
                ContentHash = candidate.ContentHash,
                AlreadyExists = exists,
                ExistingMediaId = exists ? existingId : string.Empty
            });
        }

        return response;
    }
}
