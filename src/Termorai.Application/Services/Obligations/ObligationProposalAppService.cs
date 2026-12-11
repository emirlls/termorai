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
using Termorai.Models.Obligations;
using Termorai.Permissions.Obligations;
using Termorai.Profiles.Obligations;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Termorai.Services.Obligations;

/// <summary>
/// The review center: reviewers correct, flag or reject what the AI suggested; a contract manager approves, which is
/// the only way a suggestion becomes an obligation. Suggestions follow the access of their contract.
/// </summary>
[Authorize(ObligationPermissions.Review)]
public class ObligationProposalAppService : TermoraiAppService, IObligationProposalAppService
{
    private readonly IObligationProposalRepository _proposalRepository;
    private readonly IObligationRepository _obligationRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly ObligationManager _obligationManager;
    private readonly WorkCalendarProvider _workCalendarProvider;
    private readonly AuditManager _auditManager;
    private readonly ObligationMapper _obligationMapper;

    public ObligationProposalAppService(
        IObligationProposalRepository proposalRepository,
        IObligationRepository obligationRepository,
        IContractDocumentRepository contractDocumentRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        CollectionAccessResolver collectionAccessResolver,
        ObligationManager obligationManager,
        WorkCalendarProvider workCalendarProvider,
        AuditManager auditManager,
        ObligationMapper obligationMapper
    )
    {
        _proposalRepository = proposalRepository;
        _obligationRepository = obligationRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _obligationManager = obligationManager;
        _workCalendarProvider = workCalendarProvider;
        _auditManager = auditManager;
        _obligationMapper = obligationMapper;
    }

    public async Task<PagedResultDto<ObligationProposalDto>> GetListAsync(ObligationProposalListInput input, CancellationToken cancellationToken = default)
    {
        var scope = await _collectionAccessResolver.GetScopeAsync(CurrentUser.GetId(), cancellationToken);
        var openOnly = input.Status is null;
        var total = await _proposalRepository.GetCountInScopeAsync(scope, input.Status, openOnly, input.DocumentId, cancellationToken);
        var proposals = await _proposalRepository.GetListInScopeAsync(scope, input.Status, openOnly, input.DocumentId, input.SkipCount,
            input.MaxResultCount, cancellationToken);
        return new PagedResultDto<ObligationProposalDto>(total, await ToDtosAsync(proposals, cancellationToken));
    }

    /// <summary>Every suggestion of the document's current version, decided or not.</summary>
    public async Task<List<ObligationProposalDto>> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), documentId, cancellationToken);
        var proposals = (await _proposalRepository.GetListByDocumentAsync(document.Id, cancellationToken))
            .Where(p => p.DocumentVersionId == document.CurrentVersionId)
            .ToList();
        return proposals.Select(p => ToDto(p, document)).ToList();
    }

    public async Task<ObligationProposalDto> UpdateAsync(Guid id, ObligationProposalUpdateDto input, CancellationToken cancellationToken = default)
    {
        var (proposal, document) = await GetAsync(id, cancellationToken);
        proposal.Edit(input.Title, input.Description, input.Category, input.Priority, input.ResponsibleParty, input.Recurrence);
        await _proposalRepository.UpdateAsync(proposal, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationProposalEdited, document.CollectionId, document.Id, proposal.Id,
            proposal.Title, cancellationToken);
        return ToDto(proposal, document);
    }

    public async Task<ObligationProposalDto> FlagAsync(Guid id, ObligationProposalDecisionDto input, CancellationToken cancellationToken = default)
    {
        var (proposal, document) = await GetAsync(id, cancellationToken);
        proposal.Flag(CurrentUser.GetId(), input.Note, Clock.Now);
        await _proposalRepository.UpdateAsync(proposal, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationProposalFlagged, document.CollectionId, document.Id, proposal.Id,
            proposal.Title, cancellationToken);
        return ToDto(proposal, document);
    }

    public async Task<ObligationProposalDto> RejectAsync(Guid id, ObligationProposalDecisionDto input, CancellationToken cancellationToken = default)
    {
        var (proposal, document) = await GetAsync(id, cancellationToken);
        proposal.Reject(CurrentUser.GetId(), input.Note, Clock.Now);
        await _proposalRepository.UpdateAsync(proposal, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.ObligationProposalRejected, document.CollectionId, document.Id, proposal.Id,
            proposal.Title, cancellationToken);
        return ToDto(proposal, document);
    }

    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> ApproveAsync(Guid id, ObligationProposalApproveDto input, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var (proposal, document) = await GetAsync(id, cancellationToken);
        if (!proposal.IsOpen)
        {
            throw new BusinessException(ExceptionCodes.ObligationProposal.AlreadyDecided);
        }

        document.EnsureNotArchived();
        var assignees = (input.AssigneeUserIds ?? []).Distinct().ToList();
        if (assignees.Count > 0 && (await _workspaceMembershipRepository.GetActiveUserIdsAsync(assignees, cancellationToken)).Count != assignees.Count)
        {
            throw new BusinessException(ExceptionCodes.Workspace.MemberNotFound);
        }

        var calendar = await _workCalendarProvider.GetAsync(cancellationToken);
        ObligationSchedule schedule;
        DateOnly scheduledDate;
        if (input.EventDate is { } eventDate)
        {
            // The event happened: the deadline is now a date. The rule stays on the suggestion as its source.
            schedule = ObligationSchedule.Fixed;
            scheduledDate = calendar.Offset(eventDate, input.OffsetValue, input.OffsetUnit);
        }
        else if (input.Anchor == ObligationAnchor.FixedDate && input.DueDate is null)
        {
            throw new BusinessException(ExceptionCodes.ObligationProposal.DateRequired);
        }
        else
        {
            schedule = new ObligationSchedule(input.Anchor, input.OffsetValue, input.OffsetUnit);
            scheduledDate = await _obligationManager.ResolveAsync(document, schedule, input.DueDate, calendar, cancellationToken);
        }

        var obligation = Obligation.CreateFromProposal(GuidGenerator.Create(), proposal, input.Title, input.Description, schedule, scheduledDate,
            input.BusinessDayRule, input.Recurrence, input.ReminderDaysBefore, calendar);
        obligation.Classify(input.Category, input.Priority, input.ResponsibleParty);
        obligation.SetAssignees(assignees);
        await _obligationRepository.InsertAsync(obligation, cancellationToken: cancellationToken);

        proposal.Edit(input.Title, input.Description, input.Category, input.Priority, input.ResponsibleParty, input.Recurrence);
        proposal.Approve(userId, obligation.Id, Clock.Now);
        await _proposalRepository.UpdateAsync(proposal, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(userId, AuditAction.ObligationProposalApproved, document.CollectionId, document.Id, obligation.Id,
            obligation.Title, cancellationToken);
        return _obligationMapper.ToDto(obligation, document.Title, document.DepartmentId, DateOnly.FromDateTime(Clock.Now));
    }

    private async Task<(ObligationProposal Proposal, ContractDocument Document)> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var proposal = await _proposalRepository.FindAsync(id, cancellationToken: cancellationToken)
                       ?? throw new BusinessException(ExceptionCodes.ObligationProposal.NotFound);
        try
        {
            var document = await _collectionAccessResolver.GetDocumentAsync(CurrentUser.GetId(), proposal.DocumentId, cancellationToken);
            return (proposal, document);
        }
        catch (BusinessException exception) when (exception.Code == ExceptionCodes.Document.NotFound)
        {
            // A suggestion of a contract the user cannot read does not exist for them.
            throw new BusinessException(ExceptionCodes.ObligationProposal.NotFound);
        }
    }

    private async Task<List<ObligationProposalDto>> ToDtosAsync(IReadOnlyCollection<ObligationProposal> proposals, CancellationToken cancellationToken)
    {
        var ids = proposals.Select(p => p.DocumentId).Distinct().ToList();
        var documents = (await _contractDocumentRepository.GetListAsync(d => ids.Contains(d.Id), cancellationToken: cancellationToken))
            .ToDictionary(d => d.Id);
        return proposals.Select(p => ToDto(p, documents.GetValueOrDefault(p.DocumentId))).ToList();
    }

    private static ObligationProposalDto ToDto(ObligationProposal p, ContractDocument? document) => new(
        p.Id, p.DocumentId, document?.Title, p.DocumentVersionId, document?.CurrentVersionId == p.DocumentVersionId,
        p.Category, p.Title, p.Description, p.ObligatedParty, p.ResponsibleParty, p.Priority, p.Evidence, p.Heading, p.ClauseNumber,
        p.PageNumber, p.ChunkId, p.Quality, p.Recurrence, p.Anchor, p.OffsetValue, p.OffsetUnit, p.FixedDate, p.ReferenceEvent, p.RuleText,
        Enum.GetValues<ProposalAmbiguity>().Where(flag => flag != ProposalAmbiguity.None && p.Ambiguities.HasFlag(flag)).ToList(),
        p.Status, p.ReviewedByUserId, p.ReviewedAt, p.ReviewNote, p.IsCarriedOver, p.ObligationId, p.Model, p.CreationTime);
}
