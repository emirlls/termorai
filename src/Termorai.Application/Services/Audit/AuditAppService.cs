using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Dtos.Audit;
using Termorai.Identity;
using Termorai.Managers.Workspaces;
using Termorai.Permissions.Audit;
using Termorai.Profiles.Audit;
using Termorai.Repositories.Audit;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Termorai.Services.Audit;

[Authorize(AuditPermissions.Default)]
public class AuditAppService : TermoraiAppService, IAuditAppService
{
    private readonly IContractAuditEntryRepository _contractAuditEntryRepository;
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly IUserLookup _userLookup;
    private readonly AuditMapper _auditMapper;

    public AuditAppService(
        IContractAuditEntryRepository contractAuditEntryRepository,
        WorkspaceAccessManager workspaceAccessManager,
        IUserLookup userLookup,
        AuditMapper auditMapper
    )
    {
        _contractAuditEntryRepository = contractAuditEntryRepository;
        _workspaceAccessManager = workspaceAccessManager;
        _userLookup = userLookup;
        _auditMapper = auditMapper;
    }

    public async Task<PagedResultDto<AuditEntryDto>> GetListAsync(AuditEntryListInput input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var totalCount = await _contractAuditEntryRepository.GetFilteredCountAsync(
            input.Action, input.ActorUserId, input.DocumentId, input.From, input.To, cancellationToken);
        var entries = await _contractAuditEntryRepository.GetFilteredListAsync(
            input.Action, input.ActorUserId, input.DocumentId, input.From, input.To, input.SkipCount, input.MaxResultCount, cancellationToken);
        var users = await _userLookup.GetAsync(entries.Select(e => e.ActorUserId), cancellationToken);
        return new PagedResultDto<AuditEntryDto>(totalCount, entries.Select(e => _auditMapper.ToDto(e, users.GetValueOrDefault(e.ActorUserId))).ToList());
    }
}
