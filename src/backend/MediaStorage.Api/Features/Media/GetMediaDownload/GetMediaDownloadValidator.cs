using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetMediaDownload;

public sealed class GetMediaDownloadValidator : IValidator<GetMediaDownloadQuery>
{
    public ValidationResult Validate(GetMediaDownloadQuery instance)
    {
        return string.IsNullOrWhiteSpace(instance.MediaId)
            ? ValidationResult.Failure("MediaId is required.")
            : ValidationResult.Success();
    }
}
