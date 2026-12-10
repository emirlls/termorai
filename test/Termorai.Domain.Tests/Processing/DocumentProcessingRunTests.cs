using System;
using Termorai.Constants;
using Termorai.Entities.Processing;
using Termorai.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Processing;

public class DocumentProcessingRunTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    private static DocumentProcessingRun NewRun() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);

    private static void Start(DocumentProcessingRun run, DateTime now) => run.Start(now, now.AddMinutes(-30), Guid.NewGuid());

    [Fact]
    public void Stages_run_in_order_to_completion()
    {
        var run = NewRun();
        foreach (var stage in new[] { ProcessingStage.TextExtraction, ProcessingStage.Embedding, ProcessingStage.FieldExtraction, ProcessingStage.RiskEvaluation })
        {
            run.Stage.ShouldBe(stage);
            Start(run, Now);
            run.CompleteStage(Now);
        }

        run.Status.ShouldBe(ProcessingRunStatus.Completed);
        run.ToDocumentStatus().ShouldBe(DocumentStatus.Ready);
        run.Attempts.Count.ShouldBe(4);
    }

    [Fact]
    public void An_index_only_run_completes_after_embedding()
    {
        var run = new DocumentProcessingRun(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, indexOnly: true);
        foreach (var stage in new[] { ProcessingStage.TextExtraction, ProcessingStage.Embedding })
        {
            run.Stage.ShouldBe(stage);
            Start(run, Now);
            run.CompleteStage(Now);
        }

        run.Stage.ShouldBe(ProcessingStage.Completed);
        run.Status.ShouldBe(ProcessingRunStatus.Completed);
        run.ToDocumentStatus().ShouldBe(DocumentStatus.Ready);
    }

    [Fact]
    public void A_transient_failure_is_retried_with_backoff_then_fails_the_run()
    {
        var run = NewRun();

        Start(run, Now);
        run.RetryOrFail(ExceptionCodes.LocalAiService.Unavailable, Now);
        run.Status.ShouldBe(ProcessingRunStatus.Pending);
        run.NextAttemptAt.ShouldBe(Now.AddMinutes(1));
        run.CanStart(Now, Now.AddMinutes(-30)).ShouldBeFalse();

        for (var attempt = 2; attempt <= ProcessingConstants.MaxAttemptCount; attempt++)
        {
            Start(run, run.NextAttemptAt);
            run.RetryOrFail(ExceptionCodes.LocalAiService.Unavailable, run.NextAttemptAt);
        }

        run.Status.ShouldBe(ProcessingRunStatus.Failed);
        run.FailureCode.ShouldBe(ExceptionCodes.LocalAiService.Unavailable);
        run.ToDocumentStatus().ShouldBe(DocumentStatus.Failed);
    }

    [Fact]
    public void A_failed_analysis_stage_leaves_a_warning_and_the_document_stays_usable()
    {
        var run = NewRun();
        Start(run, Now);
        run.CompleteStage(Now);
        Start(run, Now);
        run.CompleteStage(Now);

        Start(run, Now);
        run.Fail(ExceptionCodes.LocalAiService.InvalidResponse, Now);
        run.Stage.ShouldBe(ProcessingStage.RiskEvaluation);
        Start(run, Now);
        run.CompleteStage(Now);

        run.Status.ShouldBe(ProcessingRunStatus.CompletedWithWarnings);
        run.Warnings.ShouldContain(ProcessingConstants.Warnings.FieldExtractionFailed);
        run.ToDocumentStatus().ShouldBe(DocumentStatus.PartiallyReady);

        run.Retry(Now);
        run.Stage.ShouldBe(ProcessingStage.FieldExtraction);
        run.Warnings.ShouldNotContain(ProcessingConstants.Warnings.FieldExtractionFailed);
    }

    [Fact]
    public void A_completed_run_cannot_be_retried()
    {
        var run = NewRun();
        for (var i = 0; i < 4; i++)
        {
            Start(run, Now);
            run.CompleteStage(Now);
        }

        Should.Throw<BusinessException>(() => run.Retry(Now)).Code.ShouldBe(ExceptionCodes.Processing.InvalidState);
    }

    [Fact]
    public void A_stale_run_can_be_claimed_again()
    {
        var run = NewRun();
        Start(run, Now);

        run.CanStart(Now.AddMinutes(5), Now.AddMinutes(-25)).ShouldBeFalse();
        run.CanStart(Now.AddMinutes(31), Now.AddMinutes(1)).ShouldBeTrue();
    }
}
