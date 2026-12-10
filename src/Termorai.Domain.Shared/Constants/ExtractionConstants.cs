namespace Termorai.Constants;

public static class ExtractionConstants
{
    public const int FieldKeyMaxLength = 64;
    public const int ValueMaxLength = 2_000;
    public const int RawTextMaxLength = 4_000;
    public const int NoteMaxLength = 1_000;
    public const int ClauseHeadingMaxLength = 512;
    public const int ClauseTextMaxLength = 4_000;
    public const int MaxClausesPerVersion = 200;
    public const int EnumMaxLength = 32;

    /// <summary>Characters of contract text sent to the model for field extraction; the rest is reported as truncated.</summary>
    public const int MaxPromptCharacters = 24_000;
}
