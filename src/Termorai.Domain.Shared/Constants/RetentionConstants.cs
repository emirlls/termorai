namespace Termorai.Constants;

public static class RetentionConstants
{
    public const int WorkerPeriodMilliseconds = 60 * 60 * 1_000;
    public const string WorkerLockName = "Termorai:RetentionWorker";
    public const int BatchSize = 20;
}
