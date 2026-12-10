using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Risks;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Risks;

/// <summary>
/// A possible issue in a document version that needs review: which rule (and version) or source produced it, the
/// evidence, and what reviewers decided. The message is a localization code with arguments, never legal advice.
/// </summary>
public class RiskFinding : AuditedAggregateRoot<Guid>, IMultiTenant
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public FindingSource Source { get; private set; }
    public Guid? RuleId { get; private set; }
    public int? RuleVersion { get; private set; }
    public RiskRuleType? RuleType { get; private set; }
    public RiskSeverity Severity { get; private set; }
    public string MessageCode { get; private set; } = default!;
    public string MessageArgumentsJson { get; private set; } = "{}";
    public string EvidenceJson { get; private set; } = "[]";
    public string? AffectedFieldKey { get; private set; }
    public RiskFindingStatus Status { get; private set; }
    public Guid? AssigneeUserId { get; private set; }
    public string? Comment { get; private set; }
    public Guid? StatusChangedByUserId { get; private set; }
    public DateTime? StatusChangedAt { get; private set; }

    protected RiskFinding()
    {
    }

    public RiskFinding(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        RiskRule rule,
        RiskRuleMatch match
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        Source = FindingSource.Rule;
        RuleId = rule.Id;
        RuleVersion = rule.Version;
        RuleType = rule.RuleType;
        Severity = rule.Severity;
        MessageCode = MessageCodeOf(rule.RuleType);
        AffectedFieldKey = match.AffectedFieldKey;
        MessageArgumentsJson = Serialize(match.MessageArguments, RiskConstants.MessageArgumentsJsonMaxLength, "{}");
        EvidenceJson = Serialize(
            match.Evidence.Take(RiskConstants.MaxEvidencePerFinding).Select(TrimExcerpt).ToList(),
            RiskConstants.EvidenceJsonMaxLength,
            "[]");
        Status = RiskFindingStatus.Open;
    }

    public static string MessageCodeOf(RiskRuleType ruleType) => $"Risk:{ruleType}";

    public IReadOnlyList<RiskEvidence> Evidence =>
        JsonSerializer.Deserialize<List<RiskEvidence>>(EvidenceJson, JsonOptions) ?? [];

    public IReadOnlyDictionary<string, string> MessageArguments =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(MessageArgumentsJson, JsonOptions) ?? [];

    public void ChangeStatus(RiskFindingStatus status, string? comment, Guid userId, DateTime now)
    {
        if (!Enum.IsDefined(status) || status == Status)
        {
            throw new BusinessException(ExceptionCodes.RiskFinding.InvalidState);
        }

        Status = status;
        Comment = Check.Length(comment.TrimToNull(), nameof(comment), RiskConstants.CommentMaxLength) ?? Comment;
        StatusChangedByUserId = userId;
        StatusChangedAt = now;
    }

    public void Assign(Guid? assigneeUserId)
    {
        AssigneeUserId = assigneeUserId;
    }

    private static RiskEvidence TrimExcerpt(RiskEvidence evidence)
    {
        var excerpt = evidence.Excerpt is { Length: > RiskConstants.EvidenceExcerptMaxLength } text
            ? text[..RiskConstants.EvidenceExcerptMaxLength]
            : evidence.Excerpt;
        return evidence with { Excerpt = excerpt };
    }

    private static string Serialize<T>(T value, int maxLength, string fallback)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions);
        return json.Length <= maxLength ? json : fallback;
    }
}
