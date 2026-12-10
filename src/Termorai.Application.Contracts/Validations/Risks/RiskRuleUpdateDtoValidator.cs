using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Risks;

namespace Termorai.Validations.Risks;

public class RiskRuleUpdateDtoValidator : AbstractValidator<RiskRuleUpdateDto>
{
    public RiskRuleUpdateDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(RiskConstants.NameMaxLength);
        RuleFor(x => x.Description).MaximumLength(RiskConstants.DescriptionMaxLength);
        RuleFor(x => x.Severity).IsInEnum();
        RuleFor(x => x.ThresholdDays).InclusiveBetween(0, 3_650).When(x => x.ThresholdDays.HasValue);
        RuleForEach(x => x.ExtraKeywords).NotEmpty().MaximumLength(RiskConstants.NameMaxLength);
        RuleFor(x => x.ExtraKeywords!.Count).LessThanOrEqualTo(MaxKeywords).When(x => x.ExtraKeywords is not null);
    }

    private const int MaxKeywords = 20;
}
