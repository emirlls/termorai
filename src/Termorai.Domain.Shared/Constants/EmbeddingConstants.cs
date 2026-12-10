namespace Termorai.Constants;

public static class EmbeddingConstants
{
    /// <summary>Size of every stored vector (pgvector <c>vector(1024)</c>); changing it needs a migration and re-indexing.</summary>
    public const int Dimensions = 1024;

    public const int ModelNameMaxLength = 128;
    public const int InputVersionMaxLength = 64;

    /// <summary>Limits of one request to the AI service (same as its own validation).</summary>
    public const int MaxInputsPerRequest = 64;
    public const int MaxInputCharacters = 2_000;

    public const string QueryInputType = "query";
    public const string DocumentInputType = "document";
}
