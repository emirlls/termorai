using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Platform;
using Termorai.Validations.Common;

namespace Termorai.Validations.Platform;

public class PlatformWorkspaceListInputValidator : PagedListInputValidator<PlatformWorkspaceListInput>
{
    public PlatformWorkspaceListInputValidator()
    {
        RuleFor(x => x.Filter).MaximumLength(WorkspaceConstants.NameMaxLength);
    }
}
