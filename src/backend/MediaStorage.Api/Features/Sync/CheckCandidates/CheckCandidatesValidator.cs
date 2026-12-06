using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Sync.CheckCandidates;

public sealed class CheckCandidatesValidator : IValidator<CheckCandidatesCommand>
{
    public ValidationResult Validate(CheckCandidatesCommand instance)
    {
        return string.IsNullOrWhiteSpace(instance.Identity.UserId)
            ? ValidationResult.Failure("Authenticated UserId is required.")
            : ValidationResult.Success();
    }
}
