using System;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Termorai.Models.Collections;

namespace Termorai.Models.Obligations;

/// <summary>
/// Which obligations a user sees: those of contracts in the collections they may read, those assigned to them (an
/// employee reads no contracts), and, for a department manager, those of the contracts of their department.
/// </summary>
public sealed record ObligationVisibility(CollectionAccessScope Scope, Guid UserId, Guid? ManagedDepartmentId)
{
    public bool Allows(ContractDocument document, Obligation obligation) =>
        Scope.Allows(document.CollectionId)
        || obligation.AssigneeUserId == UserId
        || (ManagedDepartmentId is { } department && document.DepartmentId == department);
}
