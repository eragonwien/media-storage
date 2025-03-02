using FluentValidation;
using MediaStorage.Server.Data;

namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public class InitializeUploadRequestValidator : AbstractValidator<InitializeUploadRequest>
{
	public InitializeUploadRequestValidator()
	{
		RuleFor(x => x).NotNull();

		RuleFor(x => x.Path)
			.NotEmpty().WithMessage("Path can't be empty")
			.Must(x => Uri.TryCreate(x, UriKind.RelativeOrAbsolute, out _)).WithMessage("Path is not a valid URI")
			.Must(x => !string.IsNullOrEmpty(Path.GetFileName(x))).WithMessage("Unable to resolve file name from path")
			.Must(x => !string.IsNullOrEmpty(Path.GetExtension(x))).WithMessage("Unable to resolve file extension from path")
			.Must(x => x?.GetCategoryType() != Data.Enums.CategoryType.None).WithMessage("Unsupported content type");

		RuleFor(x => x.Hash)
			.NotEmpty().WithMessage("Hash can't be empty");
	}
}
