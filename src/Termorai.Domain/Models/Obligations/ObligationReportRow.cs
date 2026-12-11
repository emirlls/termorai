using System;

namespace Termorai.Models.Obligations;

/// <param name="DepartmentId">The department of the contracts; null for contracts without one.</param>
/// <param name="DueSoon">Open and due from today to the end of the window.</param>
public sealed record ObligationReportRow(Guid? DepartmentId, int Open, int Overdue, int DueSoon, int Completed);
