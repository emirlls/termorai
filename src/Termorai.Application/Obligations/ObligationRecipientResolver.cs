using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Termorai.Repositories.Workspaces;
using Volo.Abp.DependencyInjection;

namespace Termorai.Obligations;

/// <summary>
/// Who is told about an obligation: every assignee, or the document owner when nobody is assigned. Someone who left
/// the workspace is not.
/// </summary>
public class ObligationRecipientResolver : ITransientDependency
{
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;

    public ObligationRecipientResolver(IWorkspaceMembershipRepository workspaceMembershipRepository)
    {
        _workspaceMembershipRepository = workspaceMembershipRepository;
    }

    /// <returns>The active recipients of each obligation, by obligation id.</returns>
    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> ResolveAsync(
        IReadOnlyCollection<Obligation> obligations,
        IReadOnlyDictionary<Guid, ContractDocument> documents,
        CancellationToken cancellationToken = default
    )
    {
        var wanted = obligations.ToDictionary(o => o.Id, o => o.Assignees.Count > 0
            ? o.AssigneeUserIds
            : documents.GetValueOrDefault(o.DocumentId)?.OwnerUserId is { } owner ? [owner] : []);
        var active = (await _workspaceMembershipRepository.GetActiveUserIdsAsync(
            wanted.Values.SelectMany(ids => ids).Distinct().ToList(), cancellationToken)).ToHashSet();
        return wanted.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<Guid>)pair.Value.Where(active.Contains).ToList());
    }
}
