using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Reviews;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Reviews;

public interface IReviewTaskAppService : IApplicationService
{
    Task<PagedResultDto<ReviewTaskDto>> GetListAsync(ReviewTaskListInput input, CancellationToken cancellationToken = default);

    Task<ReviewTaskDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ReviewTaskDetailDto> CreateAsync(ReviewTaskCreateDto input, CancellationToken cancellationToken = default);

    Task<ReviewTaskDetailDto> AssignAsync(Guid id, ReviewTaskAssignDto input, CancellationToken cancellationToken = default);

    /// <summary>Moves the task along the workflow; decisions are reserved for the assignee.</summary>
    Task<ReviewTaskDetailDto> TransitionAsync(Guid id, ReviewTaskTransitionDto input, CancellationToken cancellationToken = default);

    Task<ReviewTaskDetailDto> AddCommentAsync(Guid id, ReviewCommentCreateDto input, CancellationToken cancellationToken = default);
}
