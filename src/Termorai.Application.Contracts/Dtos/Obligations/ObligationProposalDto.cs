using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>
/// An obligation the AI suggested from a clause, waiting for a person or decided. <see cref="Evidence"/> is the
/// contract's own sentence; the date rule is <see cref="FixedDate"/>, or <see cref="OffsetValue"/> (signed) in
/// <see cref="OffsetUnit"/> from the contract date <see cref="Anchor"/> or from <see cref="ReferenceEvent"/>, whose
/// date is unknown until a person gives it. <see cref="Ambiguities"/> name what to check before approving.
/// </summary>
public record ObligationProposalDto(
    Guid Id,
    Guid DocumentId,
    string? DocumentTitle,
    Guid DocumentVersionId,
    bool IsCurrentVersion,
    ObligationCategory Category,
    string Title,
    string? Description,
    string? ObligatedParty,
    ResponsibleParty ResponsibleParty,
    ObligationPriority Priority,
    string Evidence,
    string? Heading,
    string? ClauseNumber,
    int? PageNumber,
    Guid? ChunkId,
    ExtractionQuality Quality,
    ObligationRecurrence Recurrence,
    ObligationAnchor? Anchor,
    int? OffsetValue,
    ObligationOffsetUnit? OffsetUnit,
    DateOnly? FixedDate,
    string? ReferenceEvent,
    string? RuleText,
    IReadOnlyList<ProposalAmbiguity> Ambiguities,
    ObligationProposalStatus Status,
    Guid? ReviewedByUserId,
    DateTime? ReviewedAt,
    string? ReviewNote,
    bool IsCarriedOver,
    Guid? ObligationId,
    string Model,
    DateTime CreationTime
);
