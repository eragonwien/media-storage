using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Sync.UploadMedia;

public sealed class UploadMediaValidator : IValidator<UploadMediaMetadata>
{
    public ValidationResult Validate(UploadMediaMetadata instance)
    {
        return string.IsNullOrWhiteSpace(instance.ContentHash)
            ? ValidationResult.Failure("ContentHash is required in metadata.")
            : ValidationResult.Success();
    }
}
