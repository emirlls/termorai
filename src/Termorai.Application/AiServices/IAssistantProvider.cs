using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;

namespace Termorai.AiServices;

/// <summary>Answers a question from the given passages only, with the local chat model.</summary>
public interface IAssistantProvider
{
    Task<AssistantAnswerResult> AnswerAsync(AssistantAnswerRequest request, string correlationId, CancellationToken cancellationToken = default);
}
