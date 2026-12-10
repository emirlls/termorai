namespace Termorai.Constants;

public static class CorsConstants
{
    /// <summary>How long a browser may reuse an answer to its CORS pre-check (OPTIONS); Chrome caps it at 7200.</summary>
    public const int PreflightMaxAgeSeconds = 7_200;
}
