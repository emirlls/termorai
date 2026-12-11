using System;
using Termorai.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Obligations;

/// <summary>A file attached to an obligation to show it was met; the bytes live in the evidence blob container.</summary>
public class ObligationEvidence : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ObligationId { get; private set; }
    public Guid DocumentId { get; private set; }
    public string FileName { get; private set; } = default!;
    public string ContentType { get; private set; } = default!;
    public long Size { get; private set; }
    public string BlobName { get; private set; } = default!;
    public Guid UploadedByUserId { get; private set; }

    protected ObligationEvidence()
    {
    }

    public ObligationEvidence(
        Guid id,
        Guid tenantId,
        Guid obligationId,
        Guid documentId,
        Guid uploadedByUserId,
        string fileName,
        string contentType,
        long size,
        string blobName
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        ObligationId = Check.NotDefaultOrNull<Guid>(obligationId, nameof(obligationId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        UploadedByUserId = Check.NotDefaultOrNull<Guid>(uploadedByUserId, nameof(uploadedByUserId));
        FileName = Check.NotNullOrWhiteSpace(fileName, nameof(fileName), ObligationConstants.EvidenceFileNameMaxLength);
        ContentType = Check.NotNullOrWhiteSpace(contentType, nameof(contentType), ObligationConstants.EvidenceContentTypeMaxLength);
        Size = size;
        BlobName = Check.NotNullOrWhiteSpace(blobName, nameof(blobName));
    }
}
