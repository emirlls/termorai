using System;
using Termorai.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Documents;

/// <summary>
/// One uploaded file of a <see cref="ContractDocument"/>. The bytes are in the blob container under
/// <see cref="BlobName"/>; the extracted page text is a separate blob written by the pipeline.
/// </summary>
public class DocumentVersion : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid CollectionId { get; private set; }
    public int VersionNumber { get; private set; }
    public string FileName { get; private set; } = default!;
    public string ContentType { get; private set; } = default!;
    public long SizeInBytes { get; private set; }
    public string Sha256 { get; private set; } = default!;
    public string BlobName { get; private set; } = default!;
    public Guid UploadedByUserId { get; private set; }
    public DateTime UploadedAt { get; private set; }

    /// <summary>Page text written by text extraction; <c>null</c> until then.</summary>
    public string? PagesBlobName { get; private set; }

    public int? PageCount { get; private set; }
    public string? Language { get; private set; }

    protected DocumentVersion()
    {
    }

    internal DocumentVersion(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid collectionId,
        int versionNumber,
        string fileName,
        string contentType,
        long sizeInBytes,
        string sha256,
        string blobName,
        Guid uploadedByUserId,
        DateTime uploadedAt
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        CollectionId = Check.NotDefaultOrNull<Guid>(collectionId, nameof(collectionId));
        if (versionNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(versionNumber));
        }

        if (sizeInBytes <= 0)
        {
            throw new BusinessException(ExceptionCodes.Document.Empty);
        }

        VersionNumber = versionNumber;
        FileName = Check.NotNullOrWhiteSpace(fileName, nameof(fileName), ContractDocumentConstants.FileNameMaxLength);
        ContentType = Check.NotNullOrWhiteSpace(contentType, nameof(contentType), ContractDocumentConstants.ContentTypeMaxLength);
        SizeInBytes = sizeInBytes;
        Sha256 = Check.NotNullOrWhiteSpace(sha256, nameof(sha256), ContractDocumentConstants.Sha256Length);
        BlobName = Check.NotNullOrWhiteSpace(blobName, nameof(blobName), ContractDocumentConstants.BlobNameMaxLength);
        UploadedByUserId = Check.NotDefaultOrNull<Guid>(uploadedByUserId, nameof(uploadedByUserId));
        UploadedAt = uploadedAt;
    }

    /// <summary>Records the extracted page text; a retried extraction overwrites the same blob.</summary>
    public void SetExtractedText(string pagesBlobName, int pageCount, string? language)
    {
        PagesBlobName = Check.NotNullOrWhiteSpace(pagesBlobName, nameof(pagesBlobName), ContractDocumentConstants.BlobNameMaxLength);
        PageCount = pageCount < 0 ? 0 : pageCount;
        Language = Check.Length(language, nameof(language), ContractDocumentConstants.LanguageMaxLength);
    }
}
