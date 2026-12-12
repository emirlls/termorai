using System;
using Termorai.Dtos.Common;
using Termorai.Enums;

namespace Termorai.Dtos.Platform;

public class PlatformAuditEntryListInput : PagedListInput
{
    /// <summary>One workspace; every workspace when empty.</summary>
    public Guid? WorkspaceId { get; set; }
    public AuditAction? Action { get; set; }
    public Guid? ActorUserId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
