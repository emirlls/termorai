using System;
using Termorai.Constants;
using Termorai.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Documents;

/// <summary>
/// A contract inside a collection. The files live in <see cref="DocumentVersion"/>s; the document points at the
/// current one and mirrors its processing state for lists and filters.
/// </summary>
public class ContractDocument : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid CollectionId { get; private set; }
    public string Title { get; private set; } = default!;
    public Guid OwnerUserId { get; private set; }
    public DocumentStatus Status { get; private set; }
    public Guid? CurrentVersionId { get; private set; }
    public int VersionCount { get; private set; }

    /// <summary>Detected language of the current version (ISO 639-1), once extracted.</summary>
    public string? Language { get; private set; }

    public DateTime? ArchivedAt { get; private set; }

    /// <summary>The department responsible for the contract and its obligations.</summary>
    public Guid? DepartmentId { get; private set; }

    protected ContractDocument()
    {
    }

    internal ContractDocument(Guid id, Guid tenantId, Guid collectionId, string title, Guid ownerUserId) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        CollectionId = Check.NotDefaultOrNull<Guid>(collectionId, nameof(collectionId));
        OwnerUserId = Check.NotDefaultOrNull<Guid>(ownerUserId, nameof(ownerUserId));
        Rename(title);
        Status = DocumentStatus.Uploaded;
    }

    public bool IsArchived => Status == DocumentStatus.Archived;

    public void Rename(string title)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), ContractDocumentConstants.TitleMaxLength).Trim();
    }

    /// <returns>The number of the next version.</returns>
    internal int StartNextVersion()
    {
        EnsureNotArchived();
        VersionCount++;
        return VersionCount;
    }

    internal void SetCurrentVersion(Guid versionId)
    {
        CurrentVersionId = Check.NotDefaultOrNull<Guid>(versionId, nameof(versionId));
        Status = DocumentStatus.Queued;
        Language = null;
    }

    /// <summary>Mirrors the processing state of the current version; an archived document keeps its status.</summary>
    public void SyncStatus(Guid versionId, DocumentStatus status, string? language)
    {
        if (IsArchived || versionId != CurrentVersionId || status == DocumentStatus.Archived)
        {
            return;
        }

        Status = status;
        Language = language ?? Language;
    }

    public void Archive(DateTime now)
    {
        if (IsArchived)
        {
            return;
        }

        Status = DocumentStatus.Archived;
        ArchivedAt = now;
    }

    public void SetDepartment(Guid? departmentId)
    {
        DepartmentId = departmentId;
    }

    public void EnsureNotArchived()
    {
        if (IsArchived)
        {
            throw new BusinessException(ExceptionCodes.Document.Archived);
        }
    }
}
