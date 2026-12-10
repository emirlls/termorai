using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Constants;
using Termorai.Dtos.Workspaces;
using Termorai.Entities.Workspaces;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Managers.Workspaces;
using Termorai.Permissions.Workspaces;
using Termorai.Profiles.Workspaces;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Users;

namespace Termorai.Services.Workspaces;

[Authorize]
public class WorkspaceSettingsAppService : TermoraiAppService, IWorkspaceSettingsAppService
{
    private readonly IWorkspaceSettingsRepository _workspaceSettingsRepository;
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly AuditManager _auditManager;
    private readonly WorkspaceMapper _workspaceMapper;

    public WorkspaceSettingsAppService(
        IWorkspaceSettingsRepository workspaceSettingsRepository,
        WorkspaceAccessManager workspaceAccessManager,
        AuditManager auditManager,
        WorkspaceMapper workspaceMapper
    )
    {
        _workspaceSettingsRepository = workspaceSettingsRepository;
        _workspaceAccessManager = workspaceAccessManager;
        _auditManager = auditManager;
        _workspaceMapper = workspaceMapper;
    }

    [Authorize(WorkspacePermissions.Default)]
    public async Task<WorkspaceSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        return _workspaceMapper.ToDto(await _workspaceSettingsRepository.FindCurrentAsync(cancellationToken));
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task<WorkspaceSettingsDto> UpdateAsync(WorkspaceSettingsUpdateDto input, CancellationToken cancellationToken = default)
    {
        var membership = await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var settings = await _workspaceSettingsRepository.FindCurrentAsync(cancellationToken);
        if (settings is null)
        {
            settings = new WorkspaceSettings(GuidGenerator.Create(), membership.TenantId!.Value);
            settings.Update(input.MaxUploadSizeInMegabytes, input.ArchivedRetentionDays);
            await _workspaceSettingsRepository.InsertAsync(settings, autoSave: true, cancellationToken);
        }
        else
        {
            settings.Update(input.MaxUploadSizeInMegabytes, input.ArchivedRetentionDays);
            await _workspaceSettingsRepository.UpdateAsync(settings, autoSave: true, cancellationToken);
        }

        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.SettingsChanged,
            details: $"maxUpload={input.MaxUploadSizeInMegabytes}MB; retention={input.ArchivedRetentionDays}d", cancellationToken: cancellationToken);
        return _workspaceMapper.ToDto(settings);
    }
}
