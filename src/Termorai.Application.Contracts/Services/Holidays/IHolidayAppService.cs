using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Holidays;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Holidays;

/// <summary>The workspace's holidays; obligations kept to business days move when they change.</summary>
public interface IHolidayAppService : IApplicationService
{
    Task<List<HolidayDto>> GetListAsync(int? year, CancellationToken cancellationToken = default);

    Task<HolidayDto> CreateAsync(HolidayCreateDto input, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Adds Turkey's fixed-date public holidays of the year that are not there yet; returns the added ones.</summary>
    Task<List<HolidayDto>> AddNationalAsync(int year, CancellationToken cancellationToken = default);
}
