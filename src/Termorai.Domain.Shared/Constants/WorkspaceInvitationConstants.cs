namespace Termorai.Constants;

public static class WorkspaceInvitationConstants
{
    public const int EmailMaxLength = 256;
    public const int TokenByteLength = 32;

    /// <summary>SHA-256 as uppercase hex.</summary>
    public const int TokenHashLength = 64;
    public const int DefaultValidityHours = 72;
    public const int MinValidityHours = 1;
    public const int MaxValidityHours = 24 * 14;
}
