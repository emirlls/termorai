using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Obligations;
using Termorai.Enums;

namespace Termorai.Validations.Obligations;

public class ObligationProposalApproveDtoValidator : AbstractValidator<ObligationProposalApproveDto>
{
    public ObligationProposalApproveDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(ObligationConstants.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(ObligationConstants.DescriptionMaxLength);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.ResponsibleParty).IsInEnum();
        RuleFor(x => x.Anchor).IsInEnum();
        RuleFor(x => x.OffsetUnit).IsInEnum();
        RuleFor(x => x.OffsetValue).InclusiveBetween(-ObligationConstants.MaxOffset, ObligationConstants.MaxOffset);
        RuleFor(x => x.BusinessDayRule).IsInEnum();
        RuleFor(x => x.Recurrence).IsInEnum();
        // A deadline counted from a contract date or an event does not recur: it would jump back on every correction.
        RuleFor(x => x.Recurrence).Equal(ObligationRecurrence.None).When(x => x.Anchor != ObligationAnchor.FixedDate || x.EventDate is not null);
        RuleFor(x => x.EventDate).Null().When(x => x.Anchor != ObligationAnchor.FixedDate);
        RuleFor(x => x.DueDate).Null().When(x => x.EventDate is not null);
        RuleFor(x => x.ReminderDaysBefore).InclusiveBetween(0, ObligationConstants.MaxReminderDays);
        RuleFor(x => x.AssigneeUserIds!.Count).LessThanOrEqualTo(ObligationConstants.MaxAssignees).When(x => x.AssigneeUserIds is not null);
    }
}
