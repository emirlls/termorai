using System;
using Termorai.Constants;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Conversations;

/// <summary>A passage an answer cites, kept with the version and location it came from. Changed only through <see cref="ConversationMessage"/>.</summary>
public class MessageCitation : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid MessageId { get; private set; }

    /// <summary>The label the answer uses for the passage, e.g. S1.</summary>
    public string Label { get; private set; } = default!;

    public Guid ChunkId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public int? PageNumber { get; private set; }
    public string? SectionHeading { get; private set; }
    public string Quote { get; private set; } = default!;
    public int SortOrder { get; private set; }

    protected MessageCitation()
    {
    }

    internal MessageCitation(
        Guid id,
        Guid? tenantId,
        Guid messageId,
        string label,
        Guid chunkId,
        Guid documentId,
        Guid documentVersionId,
        int? pageNumber,
        string? sectionHeading,
        string quote,
        int sortOrder
    ) : base(id)
    {
        TenantId = tenantId;
        MessageId = messageId;
        Label = label.Length <= ConversationConstants.SourceLabelMaxLength ? label : label[..ConversationConstants.SourceLabelMaxLength];
        ChunkId = chunkId;
        DocumentId = documentId;
        DocumentVersionId = documentVersionId;
        PageNumber = pageNumber;
        SectionHeading = sectionHeading is { Length: > ChunkConstants.SectionHeadingMaxLength } ? sectionHeading[..ChunkConstants.SectionHeadingMaxLength] : sectionHeading;
        Quote = quote.Length <= ConversationConstants.QuoteMaxLength ? quote : quote[..ConversationConstants.QuoteMaxLength];
        SortOrder = sortOrder;
    }
}
