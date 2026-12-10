namespace Termorai.Constants;

public static class ConversationConstants
{
    public const int TitleMaxLength = 200;
    public const int QuestionMaxLength = 2_000;
    public const int ContentMaxLength = 8_000;
    public const int MaxMessagesPerConversation = 100;

    /// <summary>Previous turns sent with a follow-up question (controlled context).</summary>
    public const int HistoryTurns = 4;

    public const int QuoteMaxLength = 600;
    public const int SourceLabelMaxLength = 8;
    public const int EnumMaxLength = 32;
    public const int FailureCodeMaxLength = ProcessingConstants.FailureCodeMaxLength;
    public const int MaxAttemptCount = 2;

    /// <summary>Passages retrieved and offered to the model for one answer.</summary>
    public const int MaxSources = 6;
    public const int StaleProcessingMinutes = 20;

    public const int WorkerPeriodMilliseconds = 1_500;
    public const int WorkerBatchSize = 3;
    public const string WorkerLockName = "Termorai:AssistantAnswerWorker";
    public const string ConfigurationSection = "Assistant";
}
