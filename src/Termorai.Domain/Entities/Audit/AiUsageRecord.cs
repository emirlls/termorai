using System;
using Termorai.Constants;
using Termorai.Enums;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Audit;

/// <summary>One call to the self-hosted AI service: what for, which model, how long, whether it worked. No content.</summary>
public class AiUsageRecord : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public AiOperation Operation { get; private set; }
    public string? Model { get; private set; }
    public bool Succeeded { get; private set; }
    public string? FailureCode { get; private set; }
    public long DurationMilliseconds { get; private set; }
    public int ItemCount { get; private set; }
    public Guid? CorrelationId { get; private set; }
    public DateTime OccurredAt { get; private set; }

    protected AiUsageRecord()
    {
    }

    public AiUsageRecord(
        Guid id,
        Guid? tenantId,
        AiOperation operation,
        string? model,
        bool succeeded,
        string? failureCode,
        long durationMilliseconds,
        int itemCount,
        Guid? correlationId,
        DateTime occurredAt
    ) : base(id)
    {
        TenantId = tenantId;
        Operation = operation;
        Model = model is { Length: > ProcessingConstants.ModelNameMaxLength } ? model[..ProcessingConstants.ModelNameMaxLength] : model;
        Succeeded = succeeded;
        FailureCode = failureCode is { Length: > ProcessingConstants.FailureCodeMaxLength }
            ? failureCode[..ProcessingConstants.FailureCodeMaxLength]
            : failureCode;
        DurationMilliseconds = Math.Max(0, durationMilliseconds);
        ItemCount = Math.Max(0, itemCount);
        CorrelationId = correlationId;
        OccurredAt = occurredAt;
    }
}
