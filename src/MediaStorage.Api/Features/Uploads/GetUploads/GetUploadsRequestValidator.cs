namespace MediaStorage.Api.Features.Uploads.GetUploads;
using FluentValidation;

public sealed class GetUploadsRequestValidator : AbstractValidator<GetUploadsRequest>
{
    public GetUploadsRequestValidator()
    {
        RuleFor(x => x.Limit)
            .GreaterThanOrEqualTo(1)
            .When(x => x.Limit.HasValue);
    }
}
