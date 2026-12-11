using System;
using Termorai.Dtos.Common;
using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

public class ObligationListInput : PagedListInput
{
    public ObligationStatus? Status { get; set; }
    public bool AssignedToMe { get; set; }

    /// <summary>Only open obligations whose due date has passed.</summary>
    public bool OverdueOnly { get; set; }

    public DateOnly? DueFrom { get; set; }
    public DateOnly? DueTo { get; set; }

    /// <summary>Only obligations of contracts of this department.</summary>
    public Guid? DepartmentId { get; set; }

    /// <summary>Only obligations with a change of the contract fields waiting for a decision.</summary>
    public bool PendingChangeOnly { get; set; }
}
