namespace MediaStorage.Api.Features.MediaFiles.GetMediaFiles;
using FluentValidation;

public sealed class GetMediaFilesRequestValidator : AbstractValidator<GetMediaFilesRequest>
{
    public GetMediaFilesRequestValidator()
    {
        this.RuleFor(x => x.Limit)
            .GreaterThanOrEqualTo(1);

        this.RuleFor(x => x.Skip)
            .GreaterThanOrEqualTo(0);
    }
}
