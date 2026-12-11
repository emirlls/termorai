namespace Termorai.Constants;

public static class ObligationConstants
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2_000;
    public const int NoteMaxLength = 1_000;
    public const int EnumMaxLength = 40;
    public const int SourceFieldKeysMaxLength = 200;
    public const int MaxReminderDays = 365;
    public const int MaxAssignees = 10;

    /// <summary>The largest offset of a relative due date, in its unit (days, business days or months).</summary>
    public const int MaxOffset = 3_650;

    public const int EvidenceMaxCount = 20;
    public const int EvidenceFileNameMaxLength = 255;
    public const int EvidenceContentTypeMaxLength = 100;
    public const string EvidenceContainerName = "termorai-obligation-evidence";
    public static readonly string[] EvidenceExtensions = [".pdf", ".docx", ".png", ".jpg", ".jpeg"];

    /// <summary>Reminder lead time of each derived kind and of a new manual obligation.</summary>
    public const int ExpiryReminderDays = 30;
    public const int RenewalNoticeReminderDays = 14;
    public const int DefaultReminderDays = 7;

    public const int UpcomingDays = 30;
    public const int UpcomingListSize = 8;

    public const int ReminderBatchSize = 200;
    public const int BackfillBatchSize = 500;
    public const int ReminderPeriodMilliseconds = 60 * 60 * 1_000;
    public const string ReminderLockName = "Termorai:ObligationReminderWorker";
}
