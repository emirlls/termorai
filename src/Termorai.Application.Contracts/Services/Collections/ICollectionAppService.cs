using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Collections;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Collections;

public interface ICollectionAppService : IApplicationService
{
    /// <summary>The collections the current user may access.</summary>
    Task<PagedResultDto<CollectionDto>> GetListAsync(CollectionListInput input, CancellationToken cancellationToken = default);

    Task<CollectionDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CollectionDto> CreateAsync(CollectionSaveDto input, CancellationToken cancellationToken = default);

    Task<CollectionDto> UpdateAsync(Guid id, CollectionSaveDto input, CancellationToken cancellationToken = default);

    /// <summary>Archives the collection; its documents stay readable, nothing new can be added.</summary>
    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<CollectionMemberDto>> GetMembersAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<CollectionMemberDto>> SetMembersAsync(Guid id, CollectionMembersUpdateDto input, CancellationToken cancellationToken = default);
}
