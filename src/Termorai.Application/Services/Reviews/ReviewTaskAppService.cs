using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Reviews;
using Termorai.Entities.Reviews;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Models.Collections;
using Termorai.Permissions.Collections;
using Termorai.Permissions.Reviews;
using Termorai.Profiles.Reviews;
using Termorai.Repositories.Collections;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Reviews;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Termorai.Services.Reviews;

[Authorize(ReviewPermissions.Default)]
public class ReviewTaskAppService : TermoraiAppService, IReviewTaskAppService
{
    private readonly IReviewTaskRepository _reviewTaskRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly ICollectionRepository _collectionRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly AuditManager _auditManager;
    private readonly ReviewMapper _reviewMapper;

    public ReviewTaskAppService(
        IReviewTaskRepository reviewTaskRepository,
        IContractDocumentRepository contractDocumentRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        ICollectionRepository collectionRepository,
        CollectionAccessResolver collectionAccessResolver,
        AuditManager auditManager,
        ReviewMapper reviewMapper
    )
    {
        _reviewTaskRepository = reviewTaskRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _collectionRepository = collectionRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _auditManager = auditManager;
        _reviewMapper = reviewMapper;
    }

    public async Task<PagedResultDto<ReviewTaskDto>> GetListAsync(ReviewTaskListInput input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var scope = await _collectionAccessResolver.GetScopeAsync(userId, cancellationToken);
        var assignee = input.AssignedToMe ? userId : (Guid?)null;
        var totalCount = await _reviewTaskRepository.GetCountInScopeAsync(scope, input.Status, assignee, input.DocumentId, cancellationToken);
        var tasks = await _reviewTaskRepository.GetListInScopeAsync(
            scope, input.Status, assignee, input.DocumentId, input.SkipCount, input.MaxResultCount, cancellationToken);
        var ids = tasks.Select(t => t.DocumentId).Distinct().ToList();
        var titles = (await _contractDocumentRepository.GetListAsync(d => ids.Contains(d.Id), cancellationToken: cancellationToken))
            .ToDictionary(d => d.Id, d => d.Title);
        return new PagedResultDto<ReviewTaskDto>(totalCount, tasks.Select(t => _reviewMapper.ToDto(t, titles.GetValueOrDefault(t.DocumentId))).ToList());
    }

    public async Task<ReviewTaskDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (task, title) = await GetTaskAsync(id, cancellationToken);
        return _reviewMapper.ToDetailDto(task, title);
    }

    [Authorize(ReviewPermissions.Manage)]
    public async Task<ReviewTaskDetailDto> CreateAsync(ReviewTaskCreateDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var document = await _collectionAccessResolver.GetDocumentAsync(userId, input.DocumentId, cancellationToken);
        document.EnsureNotArchived();
        var versionId = document.CurrentVersionId ?? throw new BusinessException(ExceptionCodes.Document.VersionNotFound);
        await EnsureAssigneeAsync(input.AssigneeUserId, document.CollectionId, cancellationToken);

        var task = new ReviewTask(
            GuidGenerator.Create(), document.TenantId!.Value, document.Id, versionId, document.CollectionId, input.Title, input.AssigneeUserId, input.DueDate);
        await _reviewTaskRepository.InsertAsync(task, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.ReviewCreated, document.CollectionId, document.Id, task.Id, cancellationToken: cancellationToken);
        return _reviewMapper.ToDetailDto(task, document.Title);
    }

    [Authorize(ReviewPermissions.Manage)]
    public async Task<ReviewTaskDetailDto> AssignAsync(Guid id, ReviewTaskAssignDto input, CancellationToken cancellationToken = default)
    {
        var (task, title) = await GetTaskAsync(id, cancellationToken);
        await EnsureAssigneeAsync(input.AssigneeUserId, task.CollectionId, cancellationToken);
        task.Assign(input.AssigneeUserId, input.DueDate);
        await _reviewTaskRepository.UpdateAsync(task, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ReviewAssigned, task.CollectionId, task.DocumentId, task.Id,
            cancellationToken: cancellationToken);
        return _reviewMapper.ToDetailDto(task, title);
    }

    /// <remarks>
    /// Moving a task needs the manage permission; approving or rejecting needs the decide permission and is only
    /// open to the assignee (enforced by the task itself).
    /// </remarks>
    public async Task<ReviewTaskDetailDto> TransitionAsync(Guid id, ReviewTaskTransitionDto input, CancellationToken cancellationToken = default)
    {
        await CheckPolicyAsync(ReviewTask.IsDecision(input.Status) ? ReviewPermissions.Decide : ReviewPermissions.Manage);
        var (task, title) = await GetTaskAsync(id, cancellationToken);
        var from = task.Status;
        task.TransitionTo(input.Status, CurrentUser.GetId(), input.Note, Clock.Now, GuidGenerator.Create());
        await _reviewTaskRepository.UpdateAsync(task, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ReviewStatusChanged, task.CollectionId, task.DocumentId, task.Id,
            $"{from} -> {task.Status}", cancellationToken);
        return _reviewMapper.ToDetailDto(task, title);
    }

    public async Task<ReviewTaskDetailDto> AddCommentAsync(Guid id, ReviewCommentCreateDto input, CancellationToken cancellationToken = default)
    {
        var (task, title) = await GetTaskAsync(id, cancellationToken);
        task.AddComment(GuidGenerator.Create(), CurrentUser.GetId(), input.Text, Clock.Now);
        await _reviewTaskRepository.UpdateAsync(task, autoSave: true, cancellationToken);
        return _reviewMapper.ToDetailDto(task, title);
    }

    private async Task<(ReviewTask Task, string Title)> GetTaskAsync(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _collectionAccessResolver.GetScopeAsync(CurrentUser.GetId(), cancellationToken);
        var task = await _reviewTaskRepository.FindInScopeAsync(id, scope, cancellationToken)
                   ?? throw new BusinessException(ExceptionCodes.ReviewTask.NotFound);
        var document = await _contractDocumentRepository.GetAsync(task.DocumentId, cancellationToken: cancellationToken);
        return (task, document.Title);
    }

    /// <summary>The assignee must be an active member who can read the task's collection.</summary>
    private async Task EnsureAssigneeAsync(Guid? assigneeUserId, Guid collectionId, CancellationToken cancellationToken)
    {
        if (assigneeUserId is not { } assignee)
        {
            return;
        }

        if ((await _workspaceMembershipRepository.GetActiveUserIdsAsync([assignee], cancellationToken)).Count == 0)
        {
            throw new BusinessException(ExceptionCodes.ReviewTask.AssigneeNotInWorkspace);
        }

        var scope = await _collectionAccessResolver.GetScopeAsync(assignee, cancellationToken);
        if (!scope.Allows(collectionId))
        {
            throw new BusinessException(ExceptionCodes.ReviewTask.AssigneeNotInWorkspace);
        }
    }
}
