using System;

namespace Termorai.Dtos.Departments;

public record DepartmentDto(Guid Id, string Name, string? Description, int MemberCount, int DocumentCount);
