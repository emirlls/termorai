using System.Collections.Generic;

namespace Termorai.AiServices.Models;

/// <param name="InputType"><see cref="Constants.EmbeddingConstants.QueryInputType"/> for search questions,
/// <see cref="Constants.EmbeddingConstants.DocumentInputType"/> for contract passages.</param>
public sealed record EmbeddingRequest(string InputType, IReadOnlyList<string> Inputs);
