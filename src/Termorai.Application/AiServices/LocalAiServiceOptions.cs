using System;
using Termorai.Constants;

namespace Termorai.AiServices;

/// <summary>Settings of the local AI service (section <c>Ai</c>). The service must run on the same host or private network.</summary>
public class LocalAiServiceOptions
{
    public const string SectionName = LocalAiServiceConstants.ConfigurationSection;

    public string BaseUrl { get; set; } = LocalAiServiceConstants.DefaultBaseUrl;

    public int ChatTimeoutSeconds { get; set; } = LocalAiServiceConstants.DefaultChatTimeoutSeconds;

    public int DocumentExtractTimeoutSeconds { get; set; } = LocalAiServiceConstants.DefaultDocumentExtractTimeoutSeconds;

    public int ContractExtractTimeoutSeconds { get; set; } = LocalAiServiceConstants.DefaultContractExtractTimeoutSeconds;

    public int EmbeddingTimeoutSeconds { get; set; } = LocalAiServiceConstants.DefaultEmbeddingTimeoutSeconds;

    public int GetChatTimeoutSeconds() => ClampTimeout(ChatTimeoutSeconds);

    public int GetEmbeddingTimeoutSeconds() => ClampTimeout(EmbeddingTimeoutSeconds);

    public int GetDocumentExtractTimeoutSeconds() => ClampTimeout(DocumentExtractTimeoutSeconds);

    public int GetContractExtractTimeoutSeconds() => ClampTimeout(ContractExtractTimeoutSeconds);

    private static int ClampTimeout(int seconds)
    {
        return Math.Clamp(seconds, LocalAiServiceConstants.MinTimeoutSeconds, LocalAiServiceConstants.MaxTimeoutSeconds);
    }
}
