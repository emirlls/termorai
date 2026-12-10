using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Collections;
using Termorai.Permissions.Collections;
using Termorai.Services.Collections;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Termorai.Controllers.Collections;

[Authorize(CollectionPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class CollectionController : TermoraiController, ICollectionAppService
{
    private readonly ICollectionAppService _collectionAppService;

    public CollectionController(ICollectionAppService collectionAppService)
    {
        _collectionAppService = collectionAppService;
    }

    /// <summary>Collections the user may read.</summary>
    [HttpGet("collections")]
    public async Task<PagedResultDto<CollectionDto>> GetListAsync([FromQuery] CollectionListInput input, CancellationToken cancellationToken = default)
        => await _collectionAppService.GetListAsync(input, cancellationToken);

    [HttpGet("collections/{id:guid}")]
    public async Task<CollectionDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => await _collectionAppService.GetAsync(id, cancellationToken);

    [HttpPost("collections")]
    [Authorize(CollectionPermissions.Manage)]
    public async Task<CollectionDto> CreateAsync(CollectionSaveDto input, CancellationToken cancellationToken = default)
        => await _collectionAppService.CreateAsync(input, cancellationToken);

    [HttpPut("collections/{id:guid}")]
    [Authorize(CollectionPermissions.Manage)]
    public async Task<CollectionDto> UpdateAsync(Guid id, CollectionSaveDto input, CancellationToken cancellationToken = default)
        => await _collectionAppService.UpdateAsync(id, input, cancellationToken);

    /// <summary>Archives the collection; its documents stay readable but no new ones can be added.</summary>
    [HttpPost("collections/{id:guid}/archive")]
    [Authorize(CollectionPermissions.Manage)]
    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
        => await _collectionAppService.ArchiveAsync(id, cancellationToken);

    [HttpGet("collections/{id:guid}/members")]
    public async Task<List<CollectionMemberDto>> GetMembersAsync(Guid id, CancellationToken cancellationToken = default)
        => await _collectionAppService.GetMembersAsync(id, cancellationToken);

    /// <summary>Replaces the members who may read the collection without the view-all permission.</summary>
    [HttpPut("collections/{id:guid}/members")]
    [Authorize(CollectionPermissions.ManageAccess)]
    public async Task<List<CollectionMemberDto>> SetMembersAsync(Guid id, CollectionMembersUpdateDto input, CancellationToken cancellationToken = default)
        => await _collectionAppService.SetMembersAsync(id, input, cancellationToken);
}
