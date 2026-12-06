using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetThumbnail;

public sealed class GetThumbnailValidator : IValidator<GetThumbnailQuery>
{
    public ValidationResult Validate(GetThumbnailQuery instance)
    {
        return string.IsNullOrWhiteSpace(instance.MediaId)
            ? ValidationResult.Failure("MediaId is required.")
            : ValidationResult.Success();
    }
}
