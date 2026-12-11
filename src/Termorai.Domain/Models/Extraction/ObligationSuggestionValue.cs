using System;
using Termorai.Enums;

namespace Termorai.Models.Extraction;

/// <summary>An obligation the AI service read from a clause; <see cref="ChunkIndex"/> points at the chunk it is in.</summary>
public sealed record ObligationSuggestionValue(
    ObligationCategory Category,
    string Title,
    string? ObligatedParty,
    string Evidence,
    string? Heading,
    string? ClauseNumber,
    int? PageNumber,
    int ChunkIndex,
    ExtractionQuality Quality,
    ObligationRecurrence Recurrence,
    ObligationAnchor? Anchor,
    int? OffsetValue,
    ObligationOffsetUnit? OffsetUnit,
    DateOnly? FixedDate,
    string? ReferenceEvent,
    string? RuleText,
    ProposalAmbiguity Ambiguities);
