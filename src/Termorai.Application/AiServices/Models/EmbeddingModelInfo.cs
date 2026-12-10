namespace Termorai.AiServices.Models;

/// <summary>The model and input version new vectors are made with; stored vectors of another pair are recomputed.</summary>
public sealed record EmbeddingModelInfo(string? ModelName, string? InputVersion, AiServiceFailure? Failure)
{
    public bool Succeeded => Failure is null;

    public static EmbeddingModelInfo Success(string modelName, string inputVersion) => new(modelName, inputVersion, null);

    public static EmbeddingModelInfo Failed(AiServiceFailure failure) => new(null, null, failure);
}
