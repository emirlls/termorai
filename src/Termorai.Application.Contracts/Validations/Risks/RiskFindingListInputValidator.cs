using FluentValidation;
using Termorai.Dtos.Risks;
using Termorai.Validations.Common;

namespace Termorai.Validations.Risks;

public class RiskFindingListInputValidator : PagedListInputValidator<RiskFindingListInput>
{
    public RiskFindingListInputValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.MinSeverity).IsInEnum().When(x => x.MinSeverity.HasValue);
    }
}
