namespace Termorai.Enums;

/// <summary>Stages of the ingestion pipeline, in order.</summary>
public enum ProcessingStage
{
    /// <summary>Text, page/paragraph boundaries, language and traceable chunks (AI service, no model).</summary>
    TextExtraction = 1,

    /// <summary>Vectors of the chunks with the self-hosted embedding model.</summary>
    Embedding = 2,

    /// <summary>Structured contract fields and clauses with the local chat model.</summary>
    FieldExtraction = 3,

    /// <summary>Deterministic, tenant-configured risk rules.</summary>
    RiskEvaluation = 4,

    Completed = 5
}
