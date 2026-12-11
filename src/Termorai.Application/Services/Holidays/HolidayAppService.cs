using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Termorai.Access;
using Termorai.Constants;
using Termorai.Dtos.Holidays;
using Termorai.Entities.Holidays;
using Termorai.Enums;
using Termorai.Managers.Audit;
using Termorai.Managers.Workspaces;
using Termorai.Managers.Obligations;
using Termorai.Permissions.Workspaces;
using Termorai.Repositories.Holidays;
using Volo.Abp;
using Volo.Abp.Users;

namespace Termorai.Services.Holidays;

[Authorize(WorkspacePermissions.Default)]
public class HolidayAppService : TermoraiAppService, IHolidayAppService
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly WorkspaceAccessManager _workspaceAccessManager;
    private readonly ObligationManager _obligationManager;
    private readonly AuditManager _auditManager;

    public HolidayAppService(
        IHolidayRepository holidayRepository,
        WorkspaceAccessManager workspaceAccessManager,
        ObligationManager obligationManager,
        AuditManager auditManager
    )
    {
        _holidayRepository = holidayRepository;
        _workspaceAccessManager = workspaceAccessManager;
        _obligationManager = obligationManager;
        _auditManager = auditManager;
    }

    public async Task<List<HolidayDto>> GetListAsync(int? year, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        return (await _holidayRepository.GetOrderedListAsync(year, cancellationToken)).Select(ToDto).ToList();
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task<HolidayDto> CreateAsync(HolidayCreateDto input, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var existing = await _holidayRepository.GetOrderedListAsync(cancellationToken: cancellationToken);
        if (existing.Any(h => h.Date == input.Date))
        {
            throw new BusinessException(ExceptionCodes.Holiday.DateTaken);
        }

        EnsureRoom(existing.Count, 1);
        var holiday = new Holiday(GuidGenerator.Create(), CurrentTenant.Id!.Value, input.Date, input.Name);
        await _holidayRepository.InsertAsync(holiday, autoSave: true, cancellationToken);
        await ChangedAsync(holiday.Name, cancellationToken);
        return ToDto(holiday);
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var holiday = await _holidayRepository.FindAsync(id, cancellationToken: cancellationToken)
                      ?? throw new BusinessException(ExceptionCodes.Holiday.NotFound);
        await _holidayRepository.DeleteAsync(holiday, autoSave: true, cancellationToken);
        await ChangedAsync(holiday.Name, cancellationToken);
    }

    [Authorize(WorkspacePermissions.Manage)]
    public async Task<List<HolidayDto>> AddNationalAsync(int year, CancellationToken cancellationToken = default)
    {
        if (year is < HolidayConstants.MinYear or > HolidayConstants.MaxYear)
        {
            throw new ArgumentOutOfRangeException(nameof(year));
        }

        await _workspaceAccessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var existing = await _holidayRepository.GetOrderedListAsync(cancellationToken: cancellationToken);
        var taken = existing.Select(h => h.Date).ToHashSet();
        var added = HolidayConstants.TurkishFixedHolidays
            .Select(h => (Date: new DateOnly(year, h.Month, h.Day), h.Name))
            .Where(h => !taken.Contains(h.Date))
            .Select(h => new Holiday(GuidGenerator.Create(), CurrentTenant.Id!.Value, h.Date, h.Name))
            .ToList();
        if (added.Count == 0)
        {
            return [];
        }

        EnsureRoom(existing.Count, added.Count);
        await _holidayRepository.InsertManyAsync(added, autoSave: true, cancellationToken);
        await ChangedAsync(year.ToString(), cancellationToken);
        return added.Select(ToDto).ToList();
    }

    private async Task ChangedAsync(string details, CancellationToken cancellationToken)
    {
        await _obligationManager.RealignAsync(cancellationToken);
        await _auditManager.RecordAsync(CurrentUser.GetId(), AuditAction.HolidaysChanged, details: details, cancellationToken: cancellationToken);
    }

    private static void EnsureRoom(int count, int adding)
    {
        if (count + adding > HolidayConstants.MaxCount)
        {
            throw new BusinessException(ExceptionCodes.Holiday.Limit).WithData(ExceptionDataKeys.Max, HolidayConstants.MaxCount);
        }
    }

    private static HolidayDto ToDto(Holiday holiday) => new(holiday.Id, holiday.Date, holiday.Name);
}
