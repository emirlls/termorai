namespace Termorai.Constants;

public static class ProcessingConstants
{
    /// <summary>Version of the whole ingestion pipeline; part of every idempotency key.</summary>
    public const string PipelineVersion = "pipeline-v1";

    public const int MaxAttemptCount = 3;
    public const int StaleProcessingMinutes = 30;
    public const int FailureCodeMaxLength = 128;
    public const int ModelNameMaxLength = 128;
    public const int VersionLabelMaxLength = 64;
    public const int IdempotencyKeyMaxLength = 128;
    public const int WarningsJsonMaxLength = 2_000;
    public const int StageMaxLength = 32;

    public const int WorkerPeriodMilliseconds = 3_000;
    public const int WorkerBatchSize = 5;
    public const string WorkerLockName = "Termorai:DocumentProcessingWorker";

    /// <summary>Chunks embedded in one request to the AI service.</summary>
    public const int EmbeddingBatchSize = 32;

    public static class Warnings
    {
        public const string LowTextDensity = "LowTextDensity";
        public const string FieldExtractionFailed = "FieldExtractionFailed";
        public const string RiskEvaluationFailed = "RiskEvaluationFailed";
        public const string TextTruncated = "TextTruncated";

        /// <summary>Fields and clauses were read but the obligation suggestions failed; extraction can be retried.</summary>
        public const string ObligationSuggestionsFailed = "ObligationSuggestionsFailed";
    }
}
