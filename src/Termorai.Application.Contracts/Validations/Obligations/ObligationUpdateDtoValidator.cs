using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Obligations;

namespace Termorai.Validations.Obligations;

public class ObligationUpdateDtoValidator : AbstractValidator<ObligationUpdateDto>
{
    public ObligationUpdateDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(ObligationConstants.TitleMaxLength).When(x => x.Title is not null);
        RuleFor(x => x.Description).MaximumLength(ObligationConstants.DescriptionMaxLength);
        RuleFor(x => x.Recurrence).IsInEnum().When(x => x.Recurrence.HasValue);
        RuleFor(x => x.ReminderDaysBefore).InclusiveBetween(0, ObligationConstants.MaxReminderDays);
    }
}
