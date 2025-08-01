namespace MediaStorage.Api.Features.Shared;
using FluentValidation;

public class FormFileValidator : AbstractValidator<IFormFile>
{
    public FormFileValidator()
    {
        this.RuleFor(x => x.Length)
            .GreaterThan(0)
            .WithMessage("File is empty.");

        this.RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("File name is empty.");

        this.RuleFor(x => x.ContentType)
            .NotEmpty()
            .WithMessage("File content type is empty.");
    }
}
