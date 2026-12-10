using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Collections;
using Termorai.Enums;
using Termorai.Repositories.Collections;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Collections;

/// <summary>Collection rules that need more than the aggregate: unique names and members from the same workspace.</summary>
public class CollectionManager : DomainService
{
    private readonly ICollectionRepository _collectionRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;

    public CollectionManager(ICollectionRepository collectionRepository, IWorkspaceMembershipRepository workspaceMembershipRepository)
    {
        _collectionRepository = collectionRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
    }

    public async Task<Collection> CreateAsync(
        string name,
        string? description,
        ContractCategory category,
        CollectionKind kind,
        CollectionVisibility visibility,
        bool requiresReview,
        CancellationToken cancellationToken = default
    )
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        await EnsureNameAvailableAsync(name, null, cancellationToken);

        var collection = new Collection(GuidGenerator.Create(), tenantId, name, description, category, kind, visibility, requiresReview);
        return await _collectionRepository.InsertAsync(collection, autoSave: true, cancellationToken);
    }

    public async Task<Collection> UpdateAsync(
        Collection collection,
        string name,
        string? description,
        ContractCategory category,
        CollectionVisibility visibility,
        bool requiresReview,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureNameAvailableAsync(name, collection.Id, cancellationToken);
        collection.Update(name, description, category, visibility, requiresReview);
        return await _collectionRepository.UpdateAsync(collection, autoSave: true, cancellationToken);
    }

    /// <summary>Replaces the members; each user must be an active member of the current workspace.</summary>
    public async Task<Collection> SetMembersAsync(
        Collection collection,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default
    )
    {
        var requested = userIds.Distinct().ToList();
        var activeMembers = await _workspaceMembershipRepository.GetActiveUserIdsAsync(requested, cancellationToken);
        if (activeMembers.Count != requested.Count)
        {
            throw new BusinessException(ExceptionCodes.Collection.MemberNotInWorkspace);
        }

        collection.SetMembers(requested, Clock.Now);
        return await _collectionRepository.UpdateAsync(collection, autoSave: true, cancellationToken);
    }

    private async Task EnsureNameAvailableAsync(string name, Guid? excludedId, CancellationToken cancellationToken)
    {
        if (await _collectionRepository.NameExistsAsync(name.Trim(), excludedId, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Collection.NameTaken);
        }
    }
}
