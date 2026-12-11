using System;

namespace Termorai.Dtos.Departments;

/// <summary>The department to set; null removes it.</summary>
public record DepartmentAssignDto(Guid? DepartmentId);
