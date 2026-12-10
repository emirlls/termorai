using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Dtos.Collections;
using Termorai.Enums;
using Termorai.Identity;
using Termorai.Managers.Audit;
using Termorai.Managers.Collections;
using Termorai.Permissions.Collections;
using Termorai.Profiles.Collections;
using Termorai.Repositories.Collections;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Termorai.Services.Collections;

[Authorize(CollectionPermissions.Default)]
public class CollectionAppService : TermoraiAppService, ICollectionAppService
{
    private readonly ICollectionRepository _collectionRepository;
    private readonly CollectionManager _collectionManager;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly AuditManager _auditManager;
    private readonly IUserLookup _userLookup;
    private readonly CollectionMapper _collectionMapper;

    public CollectionAppService(
        ICollectionRepository collectionRepository,
        CollectionManager collectionManager,
        CollectionAccessResolver collectionAccessResolver,
        AuditManager auditManager,
        IUserLookup userLookup,
        CollectionMapper collectionMapper
    )
    {
        _collectionRepository = collectionRepository;
        _collectionManager = collectionManager;
        _collectionAccessResolver = collectionAccessResolver;
        _auditManager = auditManager;
        _userLookup = userLookup;
        _collectionMapper = collectionMapper;
    }

    public async Task<PagedResultDto<CollectionDto>> GetListAsync(CollectionListInput input, CancellationToken cancellationToken = default)
    {
        var scope = await _collectionAccessResolver.GetScopeAsync(CurrentUser.GetId(), cancellationToken);
        var totalCount = await _collectionRepository.GetCountInScopeAsync(scope, input.IncludeArchived, input.Filter, cancellationToken);
        var collections = await _collectionRepository.GetListInScopeAsync(
            scope, input.IncludeArchived, input.Filter, input.SkipCount, input.MaxResultCount, cancellationToken);
        return new PagedResultDto<CollectionDto>(totalCount, collections.Select(c => _collectionMapper.ToDto(c, c.Members.Count)).ToList());
    }

    public async Task<CollectionDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var collection = await _collectionAccessResolver.GetCollectionAsync(CurrentUser.GetId(), id, includeDetails: true, cancellationToken);
        return _collectionMapper.ToDto(collection, collection.Members.Count);
    }

    [Authorize(CollectionPermissions.Manage)]
    public async Task<CollectionDto> CreateAsync(CollectionSaveDto input, CancellationToken cancellationToken = default)
    {
        await _collectionAccessResolver.GetScopeAsync(CurrentUser.GetId(), cancellationToken);
        if (input.Visibility != CollectionVisibility.Restricted)
        {
            await AuthorizationService.CheckAsync(CollectionPermissions.ManageAccess);
        }

        var collection = await _collectionManager.CreateAsync(
            input.Name, input.Description, input.Category, input.Kind, input.Visibility, input.RequiresReview, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.CollectionCreated, collection.Id,
            details: VisibilityDetails(collection), cancellationToken: cancellationToken);
        return _collectionMapper.ToDto(collection, 0);
    }

    [Authorize(CollectionPermissions.Manage)]
    public async Task<CollectionDto> UpdateAsync(Guid id, CollectionSaveDto input, CancellationToken cancellationToken = default)
    {
        var collection = await _collectionAccessResolver.GetCollectionAsync(CurrentUser.GetId(), id, includeDetails: true, cancellationToken);
        var previousVisibility = collection.Visibility;
        if (input.Visibility != previousVisibility)
        {
            await AuthorizationService.CheckAsync(CollectionPermissions.ManageAccess);
        }

        collection = await _collectionManager.UpdateAsync(
            collection, input.Name, input.Description, input.Category, input.Visibility, input.RequiresReview, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.CollectionUpdated, collection.Id, cancellationToken: cancellationToken);
        if (collection.Visibility != previousVisibility)
        {
            // Opening or closing a collection to every member is an access change, recorded as one.
            await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.CollectionAccessChanged, collection.Id,
                details: VisibilityDetails(collection), cancellationToken: cancellationToken);
        }

        return _collectionMapper.ToDto(collection, collection.Members.Count);
    }

    [Authorize(CollectionPermissions.Manage)]
    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var collection = await _collectionAccessResolver.GetCollectionAsync(CurrentUser.GetId(), id, cancellationToken: cancellationToken);
        collection.Archive(Clock.Now);
        await _collectionRepository.UpdateAsync(collection, autoSave: true, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.CollectionArchived, collection.Id, cancellationToken: cancellationToken);
    }

    public async Task<List<CollectionMemberDto>> GetMembersAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var collection = await _collectionAccessResolver.GetCollectionAsync(CurrentUser.GetId(), id, includeDetails: true, cancellationToken);
        return await ToMemberDtosAsync(collection, cancellationToken);
    }

    [Authorize(CollectionPermissions.ManageAccess)]
    public async Task<List<CollectionMemberDto>> SetMembersAsync(Guid id, CollectionMembersUpdateDto input, CancellationToken cancellationToken = default)
    {
        var collection = await _collectionAccessResolver.GetCollectionAsync(CurrentUser.GetId(), id, includeDetails: true, cancellationToken);
        collection = await _collectionManager.SetMembersAsync(collection, input.UserIds, cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.CollectionAccessChanged, collection.Id,
            details: $"members={collection.Members.Count}", cancellationToken: cancellationToken);
        return await ToMemberDtosAsync(collection, cancellationToken);
    }

    private static string VisibilityDetails(Entities.Collections.Collection collection) =>
        $"kind={collection.Kind} visibility={collection.Visibility}";

    private async Task<List<CollectionMemberDto>> ToMemberDtosAsync(Entities.Collections.Collection collection, CancellationToken cancellationToken)
    {
        var users = await _userLookup.GetAsync(collection.Members.Select(m => m.UserId), cancellationToken);
        return collection.Members.Select(m => _collectionMapper.ToMemberDto(m, users.GetValueOrDefault(m.UserId))).ToList();
    }
}
