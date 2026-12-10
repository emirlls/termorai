using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Workspaces;

namespace Termorai.Validations.Workspaces;

public class WorkspaceInvitationCreateDtoValidator : AbstractValidator<WorkspaceInvitationCreateDto>
{
    public WorkspaceInvitationCreateDtoValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(WorkspaceInvitationConstants.EmailMaxLength);
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.ValidityHours)
            .InclusiveBetween(WorkspaceInvitationConstants.MinValidityHours, WorkspaceInvitationConstants.MaxValidityHours)
            .When(x => x.ValidityHours.HasValue);
    }
}
