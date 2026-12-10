namespace Termorai.Constants;

public static class WorkspaceSettingsConstants
{
    public const int DefaultMaxUploadSizeInMegabytes = 20;
    public const int MinUploadSizeInMegabytes = 1;

    /// <summary>Hard ceiling: request limits of the HTTP endpoint are sized for it.</summary>
    public const int MaxUploadSizeInMegabytes = 25;

    public const int DefaultArchivedRetentionDays = 365;
    public const int MinArchivedRetentionDays = 30;
    public const int MaxArchivedRetentionDays = 3_650;
}
