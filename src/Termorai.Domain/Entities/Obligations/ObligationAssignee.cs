using System;

namespace Termorai.Entities.Obligations;

/// <summary>A person responsible for an obligation; reminded of it and allowed to see it.</summary>
public class ObligationAssignee
{
    public Guid ObligationId { get; private set; }
    public Guid UserId { get; private set; }

    protected ObligationAssignee()
    {
    }

    internal ObligationAssignee(Guid obligationId, Guid userId)
    {
        ObligationId = obligationId;
        UserId = userId;
    }
}
