using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Volo.Abp.DependencyInjection;

namespace Termorai.AiServices;

/// <summary>Cites the first offered source unless another result is queued; keeps every request it got.</summary>
public class FakeAssistantProvider : IAssistantProvider, ISingletonDependency
{
    public const string ModelName = "fake-chat";
    public const string PromptVersion = "fake-answer-v1";

    private readonly ConcurrentQueue<AssistantAnswerResult> _results = new();

    public List<AssistantAnswerRequest> Requests { get; } = [];

    public void Enqueue(AssistantAnswerResult result) => _results.Enqueue(result);

    public Task<AssistantAnswerResult> AnswerAsync(AssistantAnswerRequest request, string correlationId, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        if (_results.TryDequeue(out var queued))
        {
            return Task.FromResult(queued);
        }

        return Task.FromResult(AssistantAnswerResult.Success($"Kaynağa göre: {request.Sources[0].Text} [S1]", false, ["S1"], ModelName, PromptVersion));
    }
}
