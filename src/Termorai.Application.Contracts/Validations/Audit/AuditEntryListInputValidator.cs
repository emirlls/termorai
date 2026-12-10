using FluentValidation;
using Termorai.Dtos.Audit;
using Termorai.Validations.Common;

namespace Termorai.Validations.Audit;

public class AuditEntryListInputValidator : PagedListInputValidator<AuditEntryListInput>
{
    public AuditEntryListInputValidator()
    {
        RuleFor(x => x.Action).IsInEnum().When(x => x.Action.HasValue);
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From.HasValue && x.To.HasValue);
    }
}
