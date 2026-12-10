using System;
using Termorai.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Workspaces;

/// <summary>
/// Upload and retention settings of one workspace; there is at most one row per tenant and a workspace without one
/// uses the defaults. The accepted file types are fixed (PDF, DOCX) by the platform.
/// </summary>
public class WorkspaceSettings : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public int MaxUploadSizeInMegabytes { get; private set; }

    /// <summary>Days an archived document is kept before it and every derived record (text, chunks, vectors) is deleted.</summary>
    public int ArchivedRetentionDays { get; private set; }

    protected WorkspaceSettings()
    {
    }

    public WorkspaceSettings(Guid id, Guid tenantId) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        MaxUploadSizeInMegabytes = WorkspaceSettingsConstants.DefaultMaxUploadSizeInMegabytes;
        ArchivedRetentionDays = WorkspaceSettingsConstants.DefaultArchivedRetentionDays;
    }

    public long MaxUploadSizeInBytes => MaxUploadSizeInMegabytes * 1024L * 1024L;

    public void Update(int maxUploadSizeInMegabytes, int archivedRetentionDays)
    {
        if (maxUploadSizeInMegabytes is < WorkspaceSettingsConstants.MinUploadSizeInMegabytes
                or > WorkspaceSettingsConstants.MaxUploadSizeInMegabytes
            || archivedRetentionDays is < WorkspaceSettingsConstants.MinArchivedRetentionDays
                or > WorkspaceSettingsConstants.MaxArchivedRetentionDays)
        {
            throw new BusinessException(ExceptionCodes.Workspace.InvalidSettings);
        }

        MaxUploadSizeInMegabytes = maxUploadSizeInMegabytes;
        ArchivedRetentionDays = archivedRetentionDays;
    }

    /// <summary>The values a workspace without a stored row uses.</summary>
    public static (int MaxUploadSizeInMegabytes, int ArchivedRetentionDays) Defaults =>
        (WorkspaceSettingsConstants.DefaultMaxUploadSizeInMegabytes, WorkspaceSettingsConstants.DefaultArchivedRetentionDays);
}
