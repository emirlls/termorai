using FluentValidation;
using Termorai.Dtos.Obligations;
using Termorai.Validations.Common;

namespace Termorai.Validations.Obligations;

public class ObligationListInputValidator : PagedListInputValidator<ObligationListInput>
{
    public ObligationListInputValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.DueTo).GreaterThanOrEqualTo(x => x.DueFrom).When(x => x.DueFrom.HasValue && x.DueTo.HasValue);
    }
}
