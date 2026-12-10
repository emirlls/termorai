using System;
using Termorai.Enums;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Processing;

/// <summary>One try of one pipeline stage, kept for the processing timeline. Changed only through <see cref="DocumentProcessingRun"/>.</summary>
public class ProcessingStageAttempt : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ProcessingRunId { get; private set; }
    public ProcessingStage Stage { get; private set; }
    public int Attempt { get; private set; }

    /// <summary>Same for every try of the stage: the version, the stage and the pipeline version.</summary>
    public string IdempotencyKey { get; private set; } = default!;

    public DateTime StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public bool? Succeeded { get; private set; }
    public string? FailureCode { get; private set; }

    protected ProcessingStageAttempt()
    {
    }

    internal ProcessingStageAttempt(
        Guid id,
        Guid? tenantId,
        Guid processingRunId,
        ProcessingStage stage,
        int attempt,
        string idempotencyKey,
        DateTime startedAt
    ) : base(id)
    {
        TenantId = tenantId;
        ProcessingRunId = processingRunId;
        Stage = stage;
        Attempt = attempt;
        IdempotencyKey = idempotencyKey;
        StartedAt = startedAt;
    }

    internal bool IsOpen => FinishedAt is null;

    internal void Finish(bool succeeded, string? failureCode, DateTime finishedAt)
    {
        Succeeded = succeeded;
        FailureCode = failureCode;
        FinishedAt = finishedAt;
    }
}
