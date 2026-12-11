namespace Termorai.Constants;

public static class ObligationConstants
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2_000;
    public const int NoteMaxLength = 1_000;
    public const int EnumMaxLength = 40;
    public const int SourceFieldKeysMaxLength = 200;
    public const int MaxReminderDays = 365;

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
