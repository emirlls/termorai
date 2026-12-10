using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Platform;

namespace Termorai.Validations.Platform;

public class PlatformWorkspaceCreateDtoValidator : AbstractValidator<PlatformWorkspaceCreateDto>
{
    public PlatformWorkspaceCreateDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(WorkspaceConstants.NameMaxLength);
        RuleFor(x => x.AdminEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(WorkspaceInvitationConstants.EmailMaxLength);
        RuleFor(x => x.ValidityHours)
            .InclusiveBetween(WorkspaceInvitationConstants.MinValidityHours, WorkspaceInvitationConstants.MaxValidityHours)
            .When(x => x.ValidityHours.HasValue);
    }
}
