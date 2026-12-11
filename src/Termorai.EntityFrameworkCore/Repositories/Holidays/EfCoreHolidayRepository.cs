using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Holidays;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Holidays;

public class EfCoreHolidayRepository : EfCoreRepository<ITermoraiDbContext, Holiday, Guid>, IHolidayRepository
{
    public EfCoreHolidayRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<Holiday>> GetOrderedListAsync(int? year = null, CancellationToken cancellationToken = default)
    {
        var from = year is { } y ? new DateOnly(y, 1, 1) : DateOnly.MinValue;
        var to = year is { } z ? new DateOnly(z, 12, 31) : DateOnly.MaxValue;
        return await (await GetQueryableAsync())
            .Where(h => h.Date >= from && h.Date <= to)
            .OrderBy(h => h.Date)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
