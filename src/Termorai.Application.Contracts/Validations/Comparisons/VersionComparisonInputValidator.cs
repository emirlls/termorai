using FluentValidation;
using Termorai.Dtos.Comparisons;

namespace Termorai.Validations.Comparisons;

public class VersionComparisonInputValidator : AbstractValidator<VersionComparisonInput>
{
    public VersionComparisonInputValidator()
    {
        RuleFor(x => x.BaseVersionId).NotEmpty();
        RuleFor(x => x.TargetVersionId).NotEmpty().NotEqual(x => x.BaseVersionId);
    }
}
