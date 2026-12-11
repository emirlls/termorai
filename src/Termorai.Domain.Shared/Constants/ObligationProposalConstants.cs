namespace Termorai.Constants;

public static class ObligationProposalConstants
{
    /// <summary>The most suggestions kept per version: a long contract is not turned into a wall of tasks.</summary>
    public const int MaxPerVersion = 20;

    public const int TitleMaxLength = ObligationConstants.TitleMaxLength;
    public const int DescriptionMaxLength = ObligationConstants.DescriptionMaxLength;
    public const int PartyMaxLength = 100;
    public const int EvidenceMaxLength = 500;
    public const int HeadingMaxLength = 512;
    public const int ClauseNumberMaxLength = 20;
    public const int RuleTextMaxLength = 200;
    public const int ReferenceEventMaxLength = 100;
    public const int NoteMaxLength = ObligationConstants.NoteMaxLength;
    public const int AmbiguitiesMaxLength = 200;
    public const int ModelMaxLength = ProcessingConstants.ModelNameMaxLength;
    public const int PromptVersionMaxLength = ProcessingConstants.VersionLabelMaxLength;
}
