using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Documents;
using Termorai.Validations.Common;

namespace Termorai.Validations.Documents;

public class ContractDocumentListInputValidator : PagedListInputValidator<ContractDocumentListInput>
{
    public ContractDocumentListInputValidator()
    {
        RuleFor(x => x.Filter).MaximumLength(ContractDocumentConstants.TitleMaxLength);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
    }
}
