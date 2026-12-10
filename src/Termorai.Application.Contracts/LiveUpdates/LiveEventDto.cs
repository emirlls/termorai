using System;
using Termorai.Enums;

namespace Termorai.LiveUpdates;

/// <summary>What the browser is told when background AI work of the user finished.</summary>
/// <param name="Subject">A short title of the record (file name, job title, role), for the message shown to the user.</param>
public sealed record LiveEventDto(LiveEventKind Kind, Guid SubjectId, string? Subject, bool Succeeded, string? FailureCode, Guid? TenantId);
