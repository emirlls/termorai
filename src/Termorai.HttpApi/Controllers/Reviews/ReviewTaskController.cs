using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Reviews;
using Termorai.Permissions.Reviews;
using Termorai.Services.Reviews;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Termorai.Controllers.Reviews;

[Authorize(ReviewPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class ReviewTaskController : TermoraiController, IReviewTaskAppService
{
    private readonly IReviewTaskAppService _reviewTaskAppService;

    public ReviewTaskController(IReviewTaskAppService reviewTaskAppService)
    {
        _reviewTaskAppService = reviewTaskAppService;
    }

    [HttpGet("review-tasks")]
    public async Task<PagedResultDto<ReviewTaskDto>> GetListAsync([FromQuery] ReviewTaskListInput input, CancellationToken cancellationToken = default)
        => await _reviewTaskAppService.GetListAsync(input, cancellationToken);

    [HttpGet("review-tasks/{id:guid}")]
    public async Task<ReviewTaskDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => await _reviewTaskAppService.GetAsync(id, cancellationToken);

    [HttpPost("review-tasks")]
    [Authorize(ReviewPermissions.Manage)]
    public async Task<ReviewTaskDetailDto> CreateAsync(ReviewTaskCreateDto input, CancellationToken cancellationToken = default)
        => await _reviewTaskAppService.CreateAsync(input, cancellationToken);

    [HttpPut("review-tasks/{id:guid}/assignee")]
    [Authorize(ReviewPermissions.Manage)]
    public async Task<ReviewTaskDetailDto> AssignAsync(Guid id, ReviewTaskAssignDto input, CancellationToken cancellationToken = default)
        => await _reviewTaskAppService.AssignAsync(id, input, cancellationToken);

    /// <summary>Moves the task to another status; approving or rejecting is open only to the assignee with the decide permission.</summary>
    [HttpPost("review-tasks/{id:guid}/transitions")]
    public async Task<ReviewTaskDetailDto> TransitionAsync(Guid id, ReviewTaskTransitionDto input, CancellationToken cancellationToken = default)
        => await _reviewTaskAppService.TransitionAsync(id, input, cancellationToken);

    [HttpPost("review-tasks/{id:guid}/comments")]
    public async Task<ReviewTaskDetailDto> AddCommentAsync(Guid id, ReviewCommentCreateDto input, CancellationToken cancellationToken = default)
        => await _reviewTaskAppService.AddCommentAsync(id, input, cancellationToken);
}
