namespace Termorai.AiServices.Models;

/// <summary>What the AI service reports about its models; <see cref="Ready"/> is false when it cannot be reached.</summary>
public sealed record AiReadiness(bool Ready, string? ChatModel, string? EmbeddingModel);
