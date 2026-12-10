using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Risks;

/// <summary>A possible issue that needs review; <see cref="MessageCode"/> is a localization key, the text is not legal advice.</summary>
public record RiskFindingDto(
    Guid Id,
    Guid DocumentId,
    Guid DocumentVersionId,
    string? DocumentTitle,
    FindingSource Source,
    Guid? RuleId,
    int? RuleVersion,
    RiskRuleType? RuleType,
    RiskSeverity Severity,
    string MessageCode,
    IReadOnlyDictionary<string, string> MessageArguments,
    IReadOnlyList<RiskEvidenceDto> Evidence,
    string? AffectedFieldKey,
    RiskFindingStatus Status,
    Guid? AssigneeUserId,
    string? Comment,
    DateTime CreationTime
);
