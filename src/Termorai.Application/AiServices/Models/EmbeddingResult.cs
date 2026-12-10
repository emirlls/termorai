using System.Collections.Generic;

namespace Termorai.AiServices.Models;

/// <param name="Vectors">One unit-length vector per input, in input order.</param>
public sealed record EmbeddingResult(
    string? ModelName,
    string? InputVersion,
    IReadOnlyList<float[]>? Vectors,
    AiServiceFailure? Failure
)
{
    public bool Succeeded => Failure is null;

    public static EmbeddingResult Success(string modelName, string inputVersion, IReadOnlyList<float[]> vectors) =>
        new(modelName, inputVersion, vectors, null);

    public static EmbeddingResult Failed(AiServiceFailure failure) => new(null, null, null, failure);
}
