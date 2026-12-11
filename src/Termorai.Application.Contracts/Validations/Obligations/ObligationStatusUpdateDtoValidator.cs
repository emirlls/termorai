using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Obligations;

namespace Termorai.Validations.Obligations;

public class ObligationStatusUpdateDtoValidator : AbstractValidator<ObligationStatusUpdateDto>
{
    public ObligationStatusUpdateDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(ObligationConstants.NoteMaxLength);
    }
}
