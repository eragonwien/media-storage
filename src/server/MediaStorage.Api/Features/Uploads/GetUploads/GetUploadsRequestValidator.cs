using FluentValidation;

namespace MediaStorage.Server.Api.Features.Uploads.GetUploads;

public sealed class GetUploadsRequestValidator : AbstractValidator<GetUploadsRequest>
{
	public GetUploadsRequestValidator()
	{
		RuleFor(x => x.Limit)
			.GreaterThanOrEqualTo(1)
			.When(x => x.Limit.HasValue);
	}
}
