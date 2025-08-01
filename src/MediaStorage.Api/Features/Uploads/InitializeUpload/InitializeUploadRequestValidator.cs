namespace MediaStorage.Api.Features.Uploads.InitializeUpload;
using FluentValidation;

public class InitializeUploadRequestValidator : AbstractValidator<InitializeUploadRequest>
{
    public InitializeUploadRequestValidator()
    {
        RuleFor(x => x.Path)
            .NotEmpty().WithMessage("Path can't be empty")
            .Must(x => Uri.TryCreate(x, UriKind.RelativeOrAbsolute, out _)).WithMessage("Path is not a valid URI")
            .Must(x => !string.IsNullOrEmpty(Path.GetFileName(x))).WithMessage("Unable to resolve file name from path")
            .Must(x => !string.IsNullOrEmpty(Path.GetExtension(x))).WithMessage("Unable to resolve file extension from path");

        RuleFor(x => x.Hash)
            .NotEmpty().WithMessage("Hash can't be empty");
    }
}
