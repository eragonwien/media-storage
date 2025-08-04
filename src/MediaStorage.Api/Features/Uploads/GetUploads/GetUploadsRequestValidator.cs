namespace MediaStorage.Api.Features.Uploads.GetUploads;
using FluentValidation;
using MediaStorage.Shared.Features.Uploads.GetUploads;

public sealed class GetUploadsRequestValidator : AbstractValidator<GetUploadsRequest>
{
    public GetUploadsRequestValidator()
    {
        this.RuleFor(x => x.Limit)
            .GreaterThanOrEqualTo(1);

        this.RuleFor(x => x.Skip)
            .GreaterThanOrEqualTo(0);
    }
}
