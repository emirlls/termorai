using System;
using Termorai.Enums;

namespace Termorai.Models.Obligations;

/// <param name="DepartmentId">Only obligations of contracts assigned to this department.</param>
/// <param name="OverdueBefore">Only open obligations due before this day (today, for "overdue").</param>
public sealed record ObligationFilter(
    ObligationStatus? Status = null,
    Guid? AssigneeUserId = null,
    Guid? DocumentId = null,
    DateOnly? DueFrom = null,
    DateOnly? DueTo = null,
    DateOnly? OverdueBefore = null,
    Guid? DepartmentId = null,
    bool PendingChangeOnly = false
);
