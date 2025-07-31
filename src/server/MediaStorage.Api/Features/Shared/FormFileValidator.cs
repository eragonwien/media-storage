using FluentValidation;

namespace MediaStorage.Server.Api.Features.Shared;

public class FormFileValidator : AbstractValidator<IFormFile>
{
	public FormFileValidator()
	{
		RuleFor(x => x.Length)
			.GreaterThan(0)
			.WithMessage("File is empty.");

		RuleFor(x => x.Name)
			.NotEmpty()
			.WithMessage("File name is empty.");

		RuleFor(x => x.ContentType)
			.NotEmpty()
			.WithMessage("File content type is empty.");
	}
}
