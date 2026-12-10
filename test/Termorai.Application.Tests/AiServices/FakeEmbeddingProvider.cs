using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Volo.Abp.DependencyInjection;

namespace Termorai.AiServices;

/// <summary>
/// Deterministic bag-of-words vectors: every normalized word sets one of the dimensions, so texts sharing words are
/// similar. Failures can be queued for <see cref="EmbedAsync"/>; the counters show what was (re)computed.
/// </summary>
public class FakeEmbeddingProvider : IEmbeddingProvider, ISingletonDependency
{
    public const string ModelName = "fake-embedding";
    public const string InputVersion = "fake-v1";

    private readonly ConcurrentQueue<EmbeddingResult> _results = new();

    public int EmbedCallCount { get; private set; }

    public int EmbeddedTextCount { get; private set; }

    public List<EmbeddingRequest> Requests { get; } = [];

    public void Enqueue(EmbeddingResult result) => _results.Enqueue(result);

    public Task<EmbeddingModelInfo> GetModelAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(EmbeddingModelInfo.Success(ModelName, InputVersion));
    }

    public Task<EmbeddingResult> EmbedAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        EmbedCallCount++;
        Requests.Add(request);
        if (_results.TryDequeue(out var queued))
        {
            return Task.FromResult(queued);
        }

        EmbeddedTextCount += request.Inputs.Count;
        return Task.FromResult(EmbeddingResult.Success(ModelName, InputVersion, request.Inputs.Select(Vectorize).ToList()));
    }

    public static float[] Vectorize(string text)
    {
        var vector = new float[EmbeddingConstants.Dimensions];
        var words = text.ToLower(CultureInfo.GetCultureInfo("tr-TR")).Split([' ', ',', '.', ':', ';', '\n', '(', ')', '—'],StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            vector[(int)(StableHash(word) % EmbeddingConstants.Dimensions)] += 1;
        }

        var length = MathF.Sqrt(vector.Sum(v => v * v));
        if (length == 0)
        {
            vector[0] = 1;
            return vector;
        }

        return vector.Select(v => v / length).ToArray();
    }

    private static uint StableHash(string word)
    {
        // FNV-1a: string.GetHashCode is randomized per process.
        var hash = 2166136261u;
        foreach (var b in Encoding.UTF8.GetBytes(word))
        {
            hash = (hash ^ b) * 16777619u;
        }

        return hash;
    }
}
