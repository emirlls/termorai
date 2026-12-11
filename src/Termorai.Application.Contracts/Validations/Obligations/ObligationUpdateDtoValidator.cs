using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Obligations;
using Termorai.Enums;

namespace Termorai.Validations.Obligations;

public class ObligationUpdateDtoValidator : AbstractValidator<ObligationUpdateDto>
{
    public ObligationUpdateDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(ObligationConstants.TitleMaxLength).When(x => x.Title is not null);
        RuleFor(x => x.Description).MaximumLength(ObligationConstants.DescriptionMaxLength);
        RuleFor(x => x.Recurrence).IsInEnum().When(x => x.Recurrence.HasValue);
        RuleFor(x => x.ReminderDaysBefore).InclusiveBetween(0, ObligationConstants.MaxReminderDays);
        RuleFor(x => x.BusinessDayRule).IsInEnum();
        RuleFor(x => x.Anchor).IsInEnum().When(x => x.Anchor.HasValue);
        RuleFor(x => x.DueDate).NotNull().When(x => x.Anchor == ObligationAnchor.FixedDate);
        RuleFor(x => x.OffsetUnit).IsInEnum().When(x => x.OffsetUnit.HasValue);
        RuleFor(x => x.OffsetValue).InclusiveBetween(-ObligationConstants.MaxOffset, ObligationConstants.MaxOffset).When(x => x.OffsetValue.HasValue);
        RuleFor(x => x.Recurrence).Must(r => r is null or ObligationRecurrence.None)
            .When(x => x.Anchor is { } anchor && anchor != ObligationAnchor.FixedDate);
    }
}
