using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Obligations;

namespace Termorai.Validations.Obligations;

public class ObligationCreateDtoValidator : AbstractValidator<ObligationCreateDto>
{
    public ObligationCreateDtoValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(ObligationConstants.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(ObligationConstants.DescriptionMaxLength);
        RuleFor(x => x.Recurrence).IsInEnum();
        RuleFor(x => x.ReminderDaysBefore).InclusiveBetween(0, ObligationConstants.MaxReminderDays);
    }
}
