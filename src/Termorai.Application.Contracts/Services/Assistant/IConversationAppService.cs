using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Assistant;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Assistant;

public interface IConversationAppService : IApplicationService
{
    Task<ConversationDetailDto> CreateAsync(ConversationCreateDto input, CancellationToken cancellationToken = default);

    /// <summary>The current user's threads, latest first.</summary>
    Task<List<ConversationDto>> GetListAsync(ConversationListInput input, CancellationToken cancellationToken = default);

    Task<ConversationDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Adds a question; the answer is produced in the background and announced as a live event.</summary>
    Task<ConversationDetailDto> AskAsync(Guid id, QuestionDto input, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
