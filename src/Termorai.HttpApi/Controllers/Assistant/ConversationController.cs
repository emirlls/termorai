using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Assistant;
using Termorai.Permissions.Assistant;
using Termorai.Services.Assistant;
using Volo.Abp;

namespace Termorai.Controllers.Assistant;

[Authorize(AssistantPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class ConversationController : TermoraiController, IConversationAppService
{
    private readonly IConversationAppService _conversationAppService;

    public ConversationController(IConversationAppService conversationAppService)
    {
        _conversationAppService = conversationAppService;
    }

    /// <summary>Starts a conversation with its first question; the answer is produced in the background.</summary>
    [HttpPost("conversations")]
    public async Task<ConversationDetailDto> CreateAsync(ConversationCreateDto input, CancellationToken cancellationToken = default)
        => await _conversationAppService.CreateAsync(input, cancellationToken);

    /// <summary>The current user's conversations, newest first.</summary>
    [HttpGet("conversations")]
    public async Task<List<ConversationDto>> GetListAsync([FromQuery] ConversationListInput input, CancellationToken cancellationToken = default)
        => await _conversationAppService.GetListAsync(input, cancellationToken);

    [HttpGet("conversations/{id:guid}")]
    public async Task<ConversationDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => await _conversationAppService.GetAsync(id, cancellationToken);

    /// <summary>Asks a follow-up question; one answer at a time per conversation.</summary>
    [HttpPost("conversations/{id:guid}/questions")]
    public async Task<ConversationDetailDto> AskAsync(Guid id, QuestionDto input, CancellationToken cancellationToken = default)
        => await _conversationAppService.AskAsync(id, input, cancellationToken);

    [HttpDelete("conversations/{id:guid}")]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => await _conversationAppService.DeleteAsync(id, cancellationToken);
}
