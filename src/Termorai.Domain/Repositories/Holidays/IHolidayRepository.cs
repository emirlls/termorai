using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Holidays;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Holidays;

public interface IHolidayRepository : IRepository<Holiday, Guid>
{
    /// <summary>The workspace's holidays by date; every year when <paramref name="year"/> is null.</summary>
    Task<List<Holiday>> GetOrderedListAsync(int? year = null, CancellationToken cancellationToken = default);
}
