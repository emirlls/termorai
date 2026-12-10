using System;
using System.Linq;
using Termorai.Constants;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Processing;

/// <summary>
/// A traceable passage of a document version: its text, where it is (page, section, offsets within the page text) and,
/// once embedded, its vector with the model that made it. Tenant, document, version and collection are kept with every
/// chunk, but retrieval never trusts them alone: candidates are resolved through the authorized collection scope.
/// </summary>
public class DocumentChunk : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public Guid CollectionId { get; private set; }
    public int ChunkIndex { get; private set; }
    public string Text { get; private set; } = default!;

    /// <summary>1-based PDF page; <c>null</c> for formats without pages (DOCX).</summary>
    public int? PageNumber { get; private set; }

    public string? SectionHeading { get; private set; }
    public int? ParagraphStart { get; private set; }
    public int? ParagraphEnd { get; private set; }

    /// <summary>Character offsets within the page text (the whole text when there is no page).</summary>
    public int? StartOffset { get; private set; }

    public int? EndOffset { get; private set; }
    public string? Language { get; private set; }

    /// <summary>SHA-256 of the text as lowercase hex.</summary>
    public string ContentHash { get; private set; } = default!;

    public int TokenCount { get; private set; }
    public string IndexVersion { get; private set; } = default!;
    public string? EmbeddingModel { get; private set; }
    public string? EmbeddingInputVersion { get; private set; }

    /// <summary>Unit-length vector of <see cref="EmbeddingConstants.Dimensions"/> values; <c>null</c> until embedded.</summary>
    public float[]? Embedding { get; private set; }

    protected DocumentChunk()
    {
    }

    public DocumentChunk(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        Guid collectionId,
        int chunkIndex,
        string text,
        int? pageNumber,
        string? sectionHeading,
        int? paragraphStart,
        int? paragraphEnd,
        int? startOffset,
        int? endOffset,
        string? language,
        string contentHash,
        int tokenCount
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        CollectionId = Check.NotDefaultOrNull<Guid>(collectionId, nameof(collectionId));
        if (chunkIndex < 0 || pageNumber <= 0 || startOffset < 0 || endOffset < startOffset || tokenCount < 0)
        {
            throw new BusinessException(ExceptionCodes.Processing.InvalidResult);
        }

        ChunkIndex = chunkIndex;
        Text = Check.NotNullOrWhiteSpace(text, nameof(text), ChunkConstants.TextMaxLength);
        PageNumber = pageNumber;
        SectionHeading = Truncate(sectionHeading.TrimToNull(), ChunkConstants.SectionHeadingMaxLength);
        ParagraphStart = paragraphStart;
        ParagraphEnd = paragraphEnd;
        StartOffset = startOffset;
        EndOffset = endOffset;
        Language = Check.Length(language.TrimToNull(), nameof(language), ContractDocumentConstants.LanguageMaxLength);
        ContentHash = Check.Length(
            Check.NotNullOrWhiteSpace(contentHash, nameof(contentHash)), nameof(contentHash),
            ChunkConstants.ContentHashLength, ChunkConstants.ContentHashLength)!;
        TokenCount = tokenCount;
        IndexVersion = ChunkConstants.IndexVersion;
    }

    public bool IsEmbedded => Embedding is not null;

    public void SetEmbedding(string model, string inputVersion, float[] vector)
    {
        if (vector.Length != EmbeddingConstants.Dimensions || !vector.All(float.IsFinite))
        {
            throw new BusinessException(ExceptionCodes.Processing.InvalidResult);
        }

        EmbeddingModel = Check.NotNullOrWhiteSpace(model, nameof(model), EmbeddingConstants.ModelNameMaxLength);
        EmbeddingInputVersion = Check.NotNullOrWhiteSpace(inputVersion, nameof(inputVersion), EmbeddingConstants.InputVersionMaxLength);
        Embedding = vector;
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}
