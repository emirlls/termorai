using System;
using Termorai.Enums;

namespace Termorai.LiveUpdates;

/// <summary>
/// Background AI work reached its final state (completed or failed; a retry is not final). Published in the unit of
/// work that stores the result.
/// </summary>
/// <param name="SubjectId">The record whose page shows the result: the document, or the conversation of an answer.</param>
/// <param name="Subject">A short title of that record (the document title), when there is one.</param>
public sealed record WorkFinishedEto(
    Guid UserId,
    Guid? TenantId,
    LiveEventKind Kind,
    Guid SubjectId,
    string? Subject,
    bool Succeeded,
    string? FailureCode
);
