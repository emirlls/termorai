using System;
using System.Collections.Generic;

namespace Termorai.Dtos.Obligations;

/// <summary>The people responsible; empty leaves the contract owner responsible.</summary>
public record ObligationAssignDto(IReadOnlyList<Guid> AssigneeUserIds);
