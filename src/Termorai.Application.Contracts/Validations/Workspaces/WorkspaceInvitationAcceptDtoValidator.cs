using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Workspaces;

namespace Termorai.Validations.Workspaces;

public class WorkspaceInvitationAcceptDtoValidator : AbstractValidator<WorkspaceInvitationAcceptDto>
{
    public WorkspaceInvitationAcceptDtoValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty()
            .MaximumLength(WorkspaceInvitationConstants.TokenHashLength)
            .Matches(TokenPattern);
    }

    /// <summary>Invitation tokens are base64url without padding.</summary>
    private const string TokenPattern = "^[A-Za-z0-9_-]+$";
}
