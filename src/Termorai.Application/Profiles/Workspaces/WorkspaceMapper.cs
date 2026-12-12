using Termorai.Constants;
using Termorai.Dtos.Workspaces;
using Termorai.Entities.Workspaces;
using Termorai.Identity;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Workspaces;

public class WorkspaceMapper : ITransientDependency
{
    public WorkspaceInvitationDto ToDto(WorkspaceInvitation invitation, string? token = null, bool emailSent = false)
    {
        return new WorkspaceInvitationDto(
            invitation.Id,
            invitation.TenantId!.Value,
            invitation.Email,
            invitation.Role,
            invitation.ExpiresAt,
            invitation.AcceptedAt is not null,
            invitation.IsRevoked,
            token,
            emailSent
        );
    }

    public WorkspaceMembershipDto ToMembershipDto(WorkspaceMembership membership, string? workspaceName)
    {
        return new WorkspaceMembershipDto(membership.TenantId!.Value, workspaceName, membership.Role, membership.JoinedAt);
    }

    public WorkspaceMemberDto ToMemberDto(WorkspaceMembership membership, UserSummary? user)
    {
        return new WorkspaceMemberDto(
            membership.Id,
            membership.UserId,
            user?.UserName,
            user?.Email,
            user?.FullName,
            membership.Role,
            membership.JoinedAt,
            membership.IsActive,
            membership.DepartmentId
        );
    }

    public WorkspaceSettingsDto ToDto(WorkspaceSettings? settings)
    {
        var (maxUpload, retention) = settings is null
            ? WorkspaceSettings.Defaults
            : (settings.MaxUploadSizeInMegabytes, settings.ArchivedRetentionDays);
        return new WorkspaceSettingsDto(
            maxUpload, retention, WorkspaceSettingsConstants.MaxUploadSizeInMegabytes, ContractDocumentConstants.SupportedExtensions);
    }
}
