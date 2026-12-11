using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Termorai.Entities.Processing;
using Termorai.Models.Extraction;
using Termorai.Repositories.Obligations;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Obligations;

/// <summary>
/// Stores the obligations the AI suggested for a version. Nothing becomes an obligation here: suggestions wait for a
/// person. A retried extraction replaces the undecided suggestions of the version and keeps the decided ones. When a
/// newer version is read, undecided suggestions of older versions are superseded; a clause that is word for word the
/// same as one already approved or rejected keeps that decision, so a re-signed contract is not reviewed twice, and
/// the obligations approved earlier are never changed by a new version.
/// </summary>
public class ObligationProposalManager : DomainService
{
    private readonly IObligationProposalRepository _proposalRepository;

    public ObligationProposalManager(IObligationProposalRepository proposalRepository)
    {
        _proposalRepository = proposalRepository;
    }

    /// <returns>The suggestions that wait for a person.</returns>
    public async Task<int> ReplaceAsync(
        DocumentVersion version,
        IReadOnlyList<DocumentChunk> chunks,
        IReadOnlyList<ObligationSuggestionValue> suggestions,
        string model,
        string promptVersion,
        CancellationToken cancellationToken = default
    )
    {
        var tenantId = version.TenantId ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        var chunkIds = chunks.ToDictionary(chunk => chunk.ChunkIndex, chunk => chunk.Id);
        var all = await _proposalRepository.GetListByDocumentAsync(version.DocumentId, cancellationToken);

        var ownUndecided = all.Where(p => p.DocumentVersionId == version.Id && p.IsOpen).ToList();
        await _proposalRepository.DeleteManyAsync(ownUndecided, cancellationToken: cancellationToken);
        var ownDecided = all.Where(p => p.DocumentVersionId == version.Id && !p.IsOpen).Select(p => p.MatchKey).ToHashSet();

        var older = all.Where(p => p.DocumentVersionId != version.Id).ToList();
        foreach (var proposal in older.Where(p => p.IsOpen))
        {
            proposal.Supersede();
        }

        await _proposalRepository.UpdateManyAsync(older, cancellationToken: cancellationToken);
        var decisions = older
            .Where(p => p.Status is Enums.ObligationProposalStatus.Approved or Enums.ObligationProposalStatus.Rejected)
            .OrderByDescending(p => p.ReviewedAt ?? p.CreationTime)
            .GroupBy(p => p.MatchKey)
            .ToDictionary(group => group.Key, group => group.First());

        var created = new List<ObligationProposal>();
        foreach (var suggestion in suggestions)
        {
            if (created.Count >= ObligationProposalConstants.MaxPerVersion || string.IsNullOrWhiteSpace(suggestion.Title)
                                                                            || string.IsNullOrWhiteSpace(suggestion.Evidence))
            {
                continue;
            }

            var proposal = new ObligationProposal(
                GuidGenerator.Create(), tenantId, version.DocumentId, version.Id, suggestion.Category, suggestion.Title,
                suggestion.ObligatedParty, suggestion.Evidence, suggestion.Heading, suggestion.ClauseNumber, suggestion.PageNumber,
                chunkIds.TryGetValue(suggestion.ChunkIndex, out var chunkId) ? chunkId : null, suggestion.Quality, suggestion.Recurrence,
                suggestion.Anchor, suggestion.OffsetValue, suggestion.OffsetUnit, suggestion.FixedDate, suggestion.ReferenceEvent,
                suggestion.RuleText, suggestion.Ambiguities, model, promptVersion);
            if (ownDecided.Contains(proposal.MatchKey) || created.Any(p => p.MatchKey == proposal.MatchKey))
            {
                continue;
            }

            if (decisions.TryGetValue(proposal.MatchKey, out var earlier))
            {
                proposal.CarryOver(earlier);
            }

            created.Add(proposal);
        }

        await _proposalRepository.InsertManyAsync(created, cancellationToken: cancellationToken);
        return created.Count(p => p.IsOpen);
    }
}
