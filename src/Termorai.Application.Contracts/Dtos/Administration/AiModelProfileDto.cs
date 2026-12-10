namespace Termorai.Dtos.Administration;

/// <summary>The self-hosted models the platform runs on; read from the AI service, changed only by deployment configuration.</summary>
public record AiModelProfileDto(
    bool Ready,
    string? ChatModel,
    string? EmbeddingModel,
    int EmbeddingDimensions,
    string PipelineVersion,
    string ExtractionSchemaVersion
);
