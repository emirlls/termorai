using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Departments;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Departments;

public class EfCoreDepartmentRepository : EfCoreRepository<ITermoraiDbContext, Department, Guid>, IDepartmentRepository
{
    public EfCoreDepartmentRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<Department>> GetOrderedListAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).OrderBy(d => d.Name).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default)
    {
        // Invariant: the database's upper() does not turn "i" into the Turkish "İ".
        var normalized = name.Trim().ToUpperInvariant();
        return await (await GetQueryableAsync())
            .AnyAsync(d => d.Name.ToUpper() == normalized && d.Id != exceptId, GetCancellationToken(cancellationToken));
    }
}
