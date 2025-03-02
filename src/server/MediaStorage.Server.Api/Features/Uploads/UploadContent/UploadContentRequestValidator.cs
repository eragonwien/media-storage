using FluentValidation;

namespace MediaStorage.Server.Api.Features.Uploads.UploadContent;

public sealed class UploadContentRequestValidator : AbstractValidator<UploadContentRequest>
{
	public UploadContentRequestValidator()
	{
		RuleFor(x => x).NotNull();

		RuleFor(x => x.File)
			.NotNull()
			.NotEmpty();
	}
}
