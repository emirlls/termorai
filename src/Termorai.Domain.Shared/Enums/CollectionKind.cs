namespace Termorai.Enums;

/// <summary>What the documents of a collection are, which decides how far they are processed. Fixed at creation.</summary>
public enum CollectionKind
{
    /// <summary>Contracts: text, indexing, field extraction and risk rules.</summary>
    Contracts = 1,

    /// <summary>General documents (policies, procedures, handbooks): text and indexing only, for search and the assistant.</summary>
    General = 2
}
