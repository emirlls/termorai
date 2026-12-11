using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Collections;
using Termorai.Entities.Documents;
using Termorai.Managers.Workspaces;
using Termorai.Models.Collections;
using Termorai.Permissions.Collections;
using Termorai.Repositories.Collections;
using Termorai.Repositories.Documents;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace Termorai.Access;

/// <summary>
/// Decides which collections a user may read in the current workspace: every collection with the view-all permission,
/// otherwise those the user was added to and those visible to all members. Requires an active membership, so a removed member loses access at
/// once. Background work resolves the scope of the user it acts for, never a broader one.
/// </summary>
public class CollectionAccessResolver : ITransientDependency
{
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly ICollectionRepository _collectionRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IPermissionChecker _permissionChecker;
    private readonly ICurrentTenant _currentTenant;

    public CollectionAccessResolver(
        WorkspaceAccessManager workspaceAccessManager,
        ICollectionRepository collectionRepository,
        IContractDocumentRepository contractDocumentRepository,
        IPermissionChecker permissionChecker,
        ICurrentTenant currentTenant
    )
    {
        _workspaceAccessManager = workspaceAccessManager;
        _collectionRepository = collectionRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _permissionChecker = permissionChecker;
        _currentTenant = currentTenant;
    }

    public async Task<CollectionAccessScope> GetScopeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(userId, cancellationToken);
        if (await _permissionChecker.IsGrantedAsync(CreatePrincipal(userId), CollectionPermissions.ViewAll))
        {
            return CollectionAccessScope.All;
        }

        return CollectionAccessScope.Limited(await _collectionRepository.GetReadableIdsAsync(userId, cancellationToken));
    }

    /// <summary>The collection when the user may read it; otherwise "not found", so foreign ids reveal nothing.</summary>
    public async Task<Collection> GetCollectionAsync(Guid userId, Guid collectionId, bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        var scope = await GetScopeAsync(userId, cancellationToken);
        return await _collectionRepository.FindInScopeAsync(collectionId, scope, includeDetails, cancellationToken)
               ?? throw new BusinessException(ExceptionCodes.Collection.NotFound);
    }

    /// <summary>The document when the user may read its collection; otherwise "not found".</summary>
    public async Task<ContractDocument> GetDocumentAsync(Guid userId, Guid documentId, CancellationToken cancellationToken = default)
    {
        var scope = await GetScopeAsync(userId, cancellationToken);
        return await _contractDocumentRepository.FindInScopeAsync(documentId, scope, cancellationToken)
               ?? throw new BusinessException(ExceptionCodes.Document.NotFound);
    }

    /// <summary>A principal carrying only the user and the tenant: permissions are granted per user and tenant.</summary>
    /// <summary>Whether the user holds the permission in the current workspace (not only the current request's caller).</summary>
    public async Task<bool> IsGrantedAsync(Guid userId, string permission) =>
        await _permissionChecker.IsGrantedAsync(CreatePrincipal(userId), permission);

    private ClaimsPrincipal CreatePrincipal(Guid userId)
    {
        var identity = new ClaimsIdentity([new Claim(AbpClaimTypes.UserId, userId.ToString())], "Termorai");
        if (_currentTenant.Id is { } tenantId)
        {
            identity.AddClaim(new Claim(AbpClaimTypes.TenantId, tenantId.ToString()));
        }

        return new ClaimsPrincipal(identity);
    }
}
