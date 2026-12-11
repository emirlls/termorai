using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Calendars;
using Termorai.Constants;
using Termorai.Dtos.Obligations;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Managers.Obligations;
using Termorai.Obligations;
using Termorai.Models.Obligations;
using Termorai.Permissions.Obligations;
using Termorai.Profiles.Obligations;
using Termorai.Repositories.Departments;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Extraction;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.Content;
using Volo.Abp.Users;

namespace Termorai.Services.Obligations;

[Authorize(ObligationPermissions.Default)]
public class ObligationAppService : TermoraiAppService, IObligationAppService
{
    private readonly IObligationRepository _obligationRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly ObligationAccessResolver _obligationAccessResolver;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly AuditManager _auditManager;
    private readonly ObligationMapper _obligationMapper;
    private readonly IObligationEvidenceRepository _evidenceRepository;
    private readonly ObligationEvidenceManager _evidenceManager;
    private readonly ObligationManager _obligationManager;
    private readonly IObligationProposalRepository _proposalRepository;
    private readonly IWorkspaceSettingsRepository _workspaceSettingsRepository;
    private readonly WorkCalendarProvider _workCalendarProvider;

    public ObligationAppService(
        IObligationRepository obligationRepository,
        IContractDocumentRepository contractDocumentRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        CollectionAccessResolver collectionAccessResolver,
        ObligationAccessResolver obligationAccessResolver,
        IDepartmentRepository departmentRepository,
        AuditManager auditManager,
        ObligationMapper obligationMapper,
        IObligationEvidenceRepository evidenceRepository,
        ObligationEvidenceManager evidenceManager,
        ObligationManager obligationManager,
        IObligationProposalRepository proposalRepository,
        IWorkspaceSettingsRepository workspaceSettingsRepository,
        WorkCalendarProvider workCalendarProvider
    )
    {
        _obligationRepository = obligationRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _obligationAccessResolver = obligationAccessResolver;
        _departmentRepository = departmentRepository;
        _auditManager = auditManager;
        _obligationMapper = obligationMapper;
        _evidenceRepository = evidenceRepository;
        _evidenceManager = evidenceManager;
        _obligationManager = obligationManager;
        _proposalRepository = proposalRepository;
        _workspaceSettingsRepository = workspaceSettingsRepository;
        _workCalendarProvider = workCalendarProvider;
    }

    private DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    public async Task<PagedResultDto<ObligationDto>> GetListAsync(ObligationListInput input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var visibility = await _obligationAccessResolver.GetVisibilityAsync(userId, cancellationToken);
        var filter = new ObligationFilter(
            input.OverdueOnly ? ObligationStatus.Open : input.Status,
            input.AssignedToMe ? userId : null,
            null,
            input.DueFrom,
            input.DueTo,
            input.OverdueOnly ? Today : null,
            input.DepartmentId,
            input.PendingChangeOnly);
        var totalCount = await _obligationRepository.GetCountInScopeAsync(visibility, filter, cancellationToken);
        var obligations = await _obligationRepository.GetListInScopeAsync(visibility, filter, input.SkipCount, input.MaxResultCount, cancellationToken);
        return new PagedResultDto<ObligationDto>(totalCount, await ToDtosAsync(obligations, cancellationToken));
    }

    public async Task<ObligationReportDto> GetReportAsync(CancellationToken cancellationToken = default)
    {
        var visibility = await _obligationAccessResolver.GetVisibilityAsync(CurrentUser.GetId(), cancellationToken);
        var rows = await _obligationRepository.GetReportAsync(visibility, Today, Today.AddDays(ObligationConstants.UpcomingDays), cancellationToken);
        var names = (await _departmentRepository.GetOrderedListAsync(cancellationToken)).ToDictionary(d => d.Id, d => d.Name);
        return new ObligationReportDto(
            ObligationConstants.UpcomingDays,
            rows
                .Select(r => new ObligationReportRowDto(
                    r.DepartmentId, r.DepartmentId is { } id ? names.GetValueOrDefault(id) : null, r.Open, r.Overdue, r.DueSoon, r.Completed))
                .OrderBy(r => r.DepartmentName is null)
                .ThenBy(r => r.DepartmentName)
                .ToList());
    }

    public async Task<List<ObligationDto>> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var visibility = await _obligationAccessResolver.GetVisibilityAsync(CurrentUser.GetId(), cancellationToken);
        var document = await _contractDocumentRepository.FindAsync(documentId, cancellationToken: cancellationToken)
                       ?? throw new BusinessException(ExceptionCodes.Document.NotFound);
        var obligations = (await _obligationRepository.GetListByDocumentAsync(document.Id, cancellationToken))
            .Where(o => visibility.Allows(document, o))
            .ToList();
        if (obligations.Count == 0 && !visibility.Scope.Allows(document.CollectionId))
        {
            throw new BusinessException(ExceptionCodes.Document.NotFound);
        }

        return await ToDtosAsync(obligations, cancellationToken);
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> CreateAsync(ObligationCreateDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var document = await _collectionAccessResolver.GetDocumentAsync(userId, input.DocumentId, cancellationToken);
        document.EnsureNotArchived();
        var assignees = input.AssigneeUserIds ?? [];
        await EnsureMembersAsync(assignees, cancellationToken);

        var calendar = await _workCalendarProvider.GetAsync(cancellationToken);
        var schedule = new ObligationSchedule(input.Anchor, input.OffsetValue, input.OffsetUnit);
        var scheduledDate = await ResolveAsync(document, schedule, input.DueDate, calendar, cancellationToken);
        var obligation = Obligation.CreateManual(
            GuidGenerator.Create(), document.TenantId!.Value, document.Id, input.Title, input.Description, schedule, scheduledDate,
            input.BusinessDayRule, input.Recurrence, input.ReminderDaysBefore, calendar);
        obligation.Classify(input.Category, input.Priority, input.ResponsibleParty);
        obligation.SetAssignees(assignees);
        await _obligationRepository.InsertAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.ObligationCreated, document.CollectionId, document.Id, obligation.Id,
            cancellationToken: cancellationToken);
        return (await ToDtosAsync([obligation], cancellationToken))[0];
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> UpdateAsync(Guid id, ObligationUpdateDto input, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        var calendar = await _workCalendarProvider.GetAsync(cancellationToken);
        obligation.Update(input.Title, input.Description, input.Recurrence, input.ReminderDaysBefore);
        obligation.Classify(input.Category ?? obligation.Category, input.Priority ?? obligation.Priority,
            input.ResponsibleParty ?? obligation.ResponsibleParty);
        if (obligation.IsDerived)
        {
            if (input.Anchor is not null || input.DueDate is not null)
            {
                throw new BusinessException(ExceptionCodes.Obligation.DerivedNotEditable);
            }

            obligation.ChangeBusinessDayRule(input.BusinessDayRule, calendar);
        }
        else
        {
            var schedule = input.Anchor is { } anchor
                ? new ObligationSchedule(anchor, input.OffsetValue ?? 0, input.OffsetUnit ?? ObligationOffsetUnit.Days)
                : obligation.Schedule;
            var scheduledDate = schedule == obligation.Schedule && input.DueDate is null
                ? obligation.ScheduledDate
                : await ResolveAsync(document, schedule, input.DueDate, calendar, cancellationToken);
            obligation.Reschedule(schedule, scheduledDate, input.BusinessDayRule, calendar);
        }

        await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationUpdated, document.CollectionId, document.Id, obligation.Id,
            cancellationToken: cancellationToken);
        return (await ToDtosAsync([obligation], cancellationToken))[0];
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationChangeResultDto> AcceptChangeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        document.EnsureNotArchived();
        var change = obligation.PendingChange ?? throw new BusinessException(ExceptionCodes.Obligation.NoPendingChange);
        var kept = await _obligationManager.AcceptChangeAsync(obligation, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationChangeAccepted, document.CollectionId, document.Id, obligation.Id,
            DescribeChange(change), cancellationToken);
        return new ObligationChangeResultDto(kept is null, kept is null ? null : (await ToDtosAsync([kept], cancellationToken))[0]);
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> DeclineChangeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        document.EnsureNotArchived();
        var change = obligation.PendingChange ?? throw new BusinessException(ExceptionCodes.Obligation.NoPendingChange);
        obligation.DeclineChange();
        await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationChangeDeclined, document.CollectionId, document.Id, obligation.Id,
            DescribeChange(change), cancellationToken);
        return (await ToDtosAsync([obligation], cancellationToken))[0];
    }

    /// <summary>The audit detail: the new date, or that the deadline was removed.</summary>
    private static string DescribeChange(ObligationChange change) =>
        change.ScheduledDate?.ToString("yyyy-MM-dd") ?? change.Kind.ToString();

    [Authorize(ObligationPermissions.Complete)]
    public async Task<ObligationDto> UpdateStatusAsync(Guid id, ObligationStatusUpdateDto input, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        var userId = CurrentUser.GetId();
        switch (input.Status)
        {
            case ObligationStatus.Completed:
                obligation.Complete(userId, input.Note, Clock.Now, await _workCalendarProvider.GetAsync(cancellationToken));
                break;
            case ObligationStatus.Dismissed:
                obligation.Dismiss(userId, input.Note, Clock.Now);
                break;
            default:
                obligation.Reopen();
                break;
        }

        await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.ObligationStatusChanged, document.CollectionId, document.Id, obligation.Id,
            input.Status.ToString(), cancellationToken);
        return (await ToDtosAsync([obligation], cancellationToken))[0];
    }

    /// <summary>
    /// With <see cref="ObligationPermissions.Manage"/> to any active members; a department manager only hands out the
    /// obligations of their department's contracts, to members of that department.
    /// </summary>
    [Authorize(ObligationPermissions.Assign)]
    public async Task<ObligationDto> AssignAsync(Guid id, ObligationAssignDto input, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        var assignees = input.AssigneeUserIds.Distinct().ToList();
        await EnsureMembersAsync(assignees, cancellationToken);
        if (!await _collectionAccessResolver.IsGrantedAsync(CurrentUser.GetId(), ObligationPermissions.Manage))
        {
            var visibility = await _obligationAccessResolver.GetVisibilityAsync(CurrentUser.GetId(), cancellationToken);
            if (visibility.ManagedDepartmentId is not { } department || document.DepartmentId != department)
            {
                throw new BusinessException(ExceptionCodes.Department.OutsideDepartment);
            }

            foreach (var assignee in assignees)
            {
                if ((await _workspaceMembershipRepository.FindByUserIdAsync(assignee, cancellationToken))?.DepartmentId != department)
                {
                    throw new BusinessException(ExceptionCodes.Department.OutsideDepartment);
                }
            }
        }

        obligation.SetAssignees(assignees);
        await _obligationRepository.UpdateAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationAssigned, document.CollectionId, document.Id, obligation.Id,
            cancellationToken: cancellationToken);
        return (await ToDtosAsync([obligation], cancellationToken))[0];
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        if (obligation.IsDerived)
        {
            throw new BusinessException(ExceptionCodes.Obligation.DerivedNotEditable);
        }

        await _evidenceManager.DeleteByObligationsAsync([obligation.Id], cancellationToken);
        // The suggestion it was approved from can be decided again.
        var proposals = await _proposalRepository.GetListByObligationAsync(obligation.Id, cancellationToken);
        proposals.ForEach(p => p.Reopen());
        await _proposalRepository.UpdateManyAsync(proposals, cancellationToken: cancellationToken);
        await _obligationRepository.DeleteAsync(obligation, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationDeleted, document.CollectionId, document.Id, obligation.Id,
            obligation.Title, cancellationToken);
    }

    [Authorize(ObligationPermissions.Complete)]
    public async Task<ObligationEvidenceDto> AddEvidenceAsync(Guid id, ObligationEvidenceUploadDto input, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        var settings = await _workspaceSettingsRepository.FindCurrentAsync(cancellationToken);
        var maxSize = settings?.MaxUploadSizeInBytes ?? Entities.Workspaces.WorkspaceSettings.Defaults.MaxUploadSizeInMegabytes * 1024L * 1024L;
        await using var stream = input.File.GetStream();
        var evidence = await _evidenceManager.AddAsync(obligation, CurrentUser.GetId(), input.File.FileName, stream, maxSize, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationEvidenceAdded, document.CollectionId, document.Id, obligation.Id,
            evidence.FileName, cancellationToken);
        return _obligationMapper.ToDto(evidence);
    }

    public async Task<IRemoteStreamContent> GetEvidenceFileAsync(Guid id, Guid evidenceId, CancellationToken cancellationToken = default)
    {
        var evidence = await GetEvidenceAsync(id, evidenceId, cancellationToken);
        var content = await _evidenceManager.GetContentAsync(evidence, cancellationToken);
        return new RemoteStreamContent(content, evidence.FileName, evidence.ContentType);
    }

    [Authorize(ObligationPermissions.Complete)]
    public async Task DeleteEvidenceAsync(Guid id, Guid evidenceId, CancellationToken cancellationToken = default)
    {
        var (obligation, document) = await GetObligationAsync(id, cancellationToken);
        var evidence = await GetEvidenceAsync(id, evidenceId, cancellationToken);
        var userId = CurrentUser.GetId();
        if (evidence.UploadedByUserId != userId && !await _collectionAccessResolver.IsGrantedAsync(userId, ObligationPermissions.Manage))
        {
            throw new AbpAuthorizationException(code: ExceptionCodes.Obligation.EvidenceNotFound);
        }

        await _evidenceManager.DeleteAsync(evidence, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.ObligationEvidenceRemoved, document.CollectionId, document.Id, obligation.Id,
            evidence.FileName, cancellationToken);
    }

    private async Task<ObligationEvidence> GetEvidenceAsync(Guid id, Guid evidenceId, CancellationToken cancellationToken)
    {
        var (obligation, _) = await GetObligationAsync(id, cancellationToken);
        var evidence = await _evidenceRepository.FindAsync(evidenceId, cancellationToken: cancellationToken);
        return evidence is not null && evidence.ObligationId == obligation.Id
            ? evidence
            : throw new BusinessException(ExceptionCodes.Obligation.EvidenceNotFound);
    }

    private Task<DateOnly> ResolveAsync(
        ContractDocument document,
        ObligationSchedule schedule,
        DateOnly? fixedDate,
        WorkCalendar calendar,
        CancellationToken cancellationToken
    ) => _obligationManager.ResolveAsync(document, schedule, fixedDate, calendar, cancellationToken);

    private ObligationDto ToDto(Obligation obligation, ContractDocument? document, IEnumerable<ObligationEvidence>? evidence = null) =>
        _obligationMapper.ToDto(obligation, document?.Title, document?.DepartmentId, Today, evidence);

    private async Task<List<ObligationDto>> ToDtosAsync(IReadOnlyCollection<Obligation> obligations, CancellationToken cancellationToken)
    {
        var documents = await GetDocumentsAsync(obligations, cancellationToken);
        var evidence = (await _evidenceRepository.GetListByObligationsAsync(obligations.Select(o => o.Id).ToList(), cancellationToken))
            .ToLookup(e => e.ObligationId);
        return obligations.Select(o => ToDto(o, documents.GetValueOrDefault(o.DocumentId), evidence[o.Id])).ToList();
    }

    private async Task<(Obligation Obligation, ContractDocument Document)> GetObligationAsync(Guid id, CancellationToken cancellationToken)
    {
        var (obligation, document, _) = await _obligationAccessResolver.GetObligationAsync(CurrentUser.GetId(), id, cancellationToken);
        return (obligation, document);
    }

    private async Task EnsureMembersAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        var distinct = userIds.Distinct().ToList();
        if (distinct.Count > 0 && (await _workspaceMembershipRepository.GetActiveUserIdsAsync(distinct, cancellationToken)).Count != distinct.Count)
        {
            throw new BusinessException(ExceptionCodes.Workspace.MemberNotFound);
        }
    }

    private async Task<Dictionary<Guid, ContractDocument>> GetDocumentsAsync(IEnumerable<Obligation> obligations, CancellationToken cancellationToken)
    {
        var ids = obligations.Select(o => o.DocumentId).Distinct().ToList();
        var documents = await _contractDocumentRepository.GetListAsync(d => ids.Contains(d.Id), cancellationToken: cancellationToken);
        return documents.ToDictionary(d => d.Id);
    }
}
