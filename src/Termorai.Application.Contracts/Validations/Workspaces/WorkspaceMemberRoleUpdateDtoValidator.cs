using FluentValidation;
using Termorai.Dtos.Workspaces;

namespace Termorai.Validations.Workspaces;

public class WorkspaceMemberRoleUpdateDtoValidator : AbstractValidator<WorkspaceMemberRoleUpdateDto>
{
    public WorkspaceMemberRoleUpdateDtoValidator()
    {
        RuleFor(x => x.Role).IsInEnum();
    }
}
