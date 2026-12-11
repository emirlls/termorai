using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Obligations;

namespace Termorai.Validations.Obligations;

public class ObligationProposalDecisionDtoValidator : AbstractValidator<ObligationProposalDecisionDto>
{
    public ObligationProposalDecisionDtoValidator()
    {
        RuleFor(x => x.Note).MaximumLength(ObligationProposalConstants.NoteMaxLength);
    }
}
