using System;
using Termorai.Dtos.Common;
using Termorai.Enums;

namespace Termorai.Dtos.Audit;

public class AuditEntryListInput : PagedListInput
{
    public AuditAction? Action { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? DocumentId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
