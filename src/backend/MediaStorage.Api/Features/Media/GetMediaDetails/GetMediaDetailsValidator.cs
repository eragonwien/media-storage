using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetMediaDetails;

public sealed class GetMediaDetailsValidator : IValidator<GetMediaDetailsQuery>
{
    public ValidationResult Validate(GetMediaDetailsQuery instance)
    {
        return string.IsNullOrWhiteSpace(instance.Request.MediaId)
            ? ValidationResult.Failure("MediaId is required.")
            : ValidationResult.Success();
    }
}
