using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Obligations;

namespace Termorai.Validations.Obligations;

public class ObligationProposalUpdateDtoValidator : AbstractValidator<ObligationProposalUpdateDto>
{
    public ObligationProposalUpdateDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(ObligationProposalConstants.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(ObligationProposalConstants.DescriptionMaxLength);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.ResponsibleParty).IsInEnum();
        RuleFor(x => x.Recurrence).IsInEnum();
    }
}
