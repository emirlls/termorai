namespace Termorai.Constants;

public static class ChunkConstants
{
    public const int TextMaxLength = 8_000;
    public const int SectionHeadingMaxLength = 512;
    public const int ContentHashLength = 64;
    public const int MaxChunksPerVersion = 5_000;

    /// <summary>Version of the chunk layout (boundaries, metadata); a change requires re-indexing.</summary>
    public const string IndexVersion = "chunks-v1";
}
