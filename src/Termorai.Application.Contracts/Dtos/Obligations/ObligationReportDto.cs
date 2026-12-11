using System;
using System.Collections.Generic;

namespace Termorai.Dtos.Obligations;

/// <summary>Obligations the user sees, counted by the department of their contract.</summary>
/// <param name="DueSoonDays">The window of <see cref="ObligationReportRowDto.DueSoon"/> in days from today.</param>
public record ObligationReportDto(int DueSoonDays, IReadOnlyList<ObligationReportRowDto> Rows);

/// <param name="DepartmentId">Null for contracts without a department.</param>
public record ObligationReportRowDto(Guid? DepartmentId, string? DepartmentName, int Open, int Overdue, int DueSoon, int Completed);
