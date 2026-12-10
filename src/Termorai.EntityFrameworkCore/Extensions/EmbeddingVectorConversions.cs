using System;
using System.Linq;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Termorai.Extensions;

/// <summary>
/// The provider-neutral storage of an embedding: the floats as raw bytes. The host maps the same property to a
/// pgvector column instead (see the host's vector store configuration); this form serves other providers and tests.
/// </summary>
public static class EmbeddingVectorConversions
{
    public static ValueConverter<float[], byte[]> ToBytes { get; } = new(
        vector => ToByteArray(vector),
        bytes => ToFloatArray(bytes)
    );

    /// <summary>Compares by value, so EF notices a replaced vector and does not treat equal vectors as changed.</summary>
    public static ValueComparer<float[]> Comparer { get; } = new(
        (left, right) => left != null && right != null ? left.SequenceEqual(right) : left == right,
        vector => vector.Aggregate(0, (hash, value) => HashCode.Combine(hash, value.GetHashCode())),
        vector => vector.ToArray()
    );

    private static byte[] ToByteArray(float[] vector)
    {
        var bytes = new byte[vector.Length * sizeof(float)];
        Buffer.BlockCopy(vector, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static float[] ToFloatArray(byte[] bytes)
    {
        var vector = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, vector, 0, vector.Length * sizeof(float));
        return vector;
    }
}
