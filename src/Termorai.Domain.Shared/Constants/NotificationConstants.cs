namespace Termorai.Constants;

public static class NotificationConstants
{
    public const int SubjectMaxLength = 200;
    public const int FailureCodeMaxLength = ProcessingConstants.FailureCodeMaxLength;
    public const int KindMaxLength = 32;
    public const int RetentionDays = 30;
    public const int MaxListCount = 50;
    public const int CleanupPeriodMilliseconds = 60 * 60 * 1_000;
    public const string CleanupLockName = "Termorai:NotificationRetentionWorker";
}
