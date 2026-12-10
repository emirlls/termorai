using System;

namespace Termorai.Models.Risks;

public sealed record RiskTextPassage(Guid ChunkId, int? PageNumber, string Text);
