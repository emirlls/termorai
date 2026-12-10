namespace Termorai.Constants;

public static class SearchConstants
{
    public const int QueryMaxLength = 500;
    public const int DefaultResultCount = 20;
    public const int MaxResultCount = 50;

    /// <summary>Candidates fetched from each half (keyword, vector) before they are fused.</summary>
    public const int CandidatePoolSize = 50;

    /// <summary>Reciprocal-rank-fusion damping constant.</summary>
    public const int ReciprocalRankConstant = 60;

    public const int SnippetLength = 300;
}
