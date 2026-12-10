using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;

namespace Termorai.AiServices;

/// <summary>Turns text into vectors with the local embedding model; independent of the chat model.</summary>
public interface IEmbeddingProvider
{
    /// <summary>Cheap (no inference): which model and input version <see cref="EmbedAsync"/> uses now.</summary>
    Task<EmbeddingModelInfo> GetModelAsync(CancellationToken cancellationToken = default);

    Task<EmbeddingResult> EmbedAsync(EmbeddingRequest request, CancellationToken cancellationToken = default);
}
