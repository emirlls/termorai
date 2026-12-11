using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Departments;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Departments;

public interface IDepartmentRepository : IRepository<Department, Guid>
{
    Task<List<Department>> GetOrderedListAsync(CancellationToken cancellationToken = default);

    /// <summary>Case-insensitive; the name of another department of the current workspace.</summary>
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default);
}
