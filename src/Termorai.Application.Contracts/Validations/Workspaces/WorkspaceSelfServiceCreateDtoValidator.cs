using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Workspaces;

namespace Termorai.Validations.Workspaces;

public class WorkspaceSelfServiceCreateDtoValidator : AbstractValidator<WorkspaceSelfServiceCreateDto>
{
    public WorkspaceSelfServiceCreateDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(WorkspaceConstants.NameMaxLength);
    }
}
