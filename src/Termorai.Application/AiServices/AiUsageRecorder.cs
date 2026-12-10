using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Audit;
using Termorai.Enums;
using Termorai.Repositories.Audit;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Termorai.AiServices;

/// <summary>
/// Records each AI service call (operation, model, duration, outcome, never content) in its own transaction, so a
/// failed business transaction still leaves the usage record for the metrics.
/// </summary>
public class AiUsageRecorder : ITransientDependency
{
    private readonly IAiUsageRecordRepository _aiUsageRecordRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public AiUsageRecorder(
        IAiUsageRecordRepository aiUsageRecordRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator,
        IClock clock
    )
    {
        _aiUsageRecordRepository = aiUsageRecordRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    public static Stopwatch Start() => Stopwatch.StartNew();

    public async Task RecordAsync(
        Guid? tenantId,
        AiOperation operation,
        string? model,
        string? failureCode,
        Stopwatch stopwatch,
        int itemCount,
        Guid? correlationId,
        CancellationToken cancellationToken = default
    )
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        await _aiUsageRecordRepository.InsertAsync(
            new AiUsageRecord(_guidGenerator.Create(), tenantId, operation, model, failureCode is null, failureCode,
                stopwatch.ElapsedMilliseconds, itemCount, correlationId, _clock.Now),
            autoSave: true,
            cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
    }
}
