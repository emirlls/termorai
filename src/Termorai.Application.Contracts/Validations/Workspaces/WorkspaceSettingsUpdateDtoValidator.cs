using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Workspaces;

namespace Termorai.Validations.Workspaces;

public class WorkspaceSettingsUpdateDtoValidator : AbstractValidator<WorkspaceSettingsUpdateDto>
{
    public WorkspaceSettingsUpdateDtoValidator()
    {
        RuleFor(x => x.MaxUploadSizeInMegabytes)
            .InclusiveBetween(WorkspaceSettingsConstants.MinUploadSizeInMegabytes, WorkspaceSettingsConstants.MaxUploadSizeInMegabytes);
        RuleFor(x => x.ArchivedRetentionDays)
            .InclusiveBetween(WorkspaceSettingsConstants.MinArchivedRetentionDays, WorkspaceSettingsConstants.MaxArchivedRetentionDays);
    }
}
