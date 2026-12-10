using System;
using System.Collections.Generic;

namespace Termorai.Processors;

/// <summary>Vectors of a version's chunks, keyed by chunk id, with the model that made them.</summary>
public sealed record EmbeddingBatch(string Model, string InputVersion, IReadOnlyDictionary<Guid, float[]> Vectors);
