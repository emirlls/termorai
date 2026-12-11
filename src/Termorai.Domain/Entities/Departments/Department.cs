using System;
using Termorai.Constants;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Departments;

/// <summary>
/// A unit of the company (finance, IT, purchasing …). Contracts are assigned to a department, members belong to one;
/// a department manager sees and hands out the obligations of the department's contracts.
/// </summary>
public class Department : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }

    protected Department()
    {
    }

    public Department(Guid id, Guid tenantId, string name, string? description) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        Update(name, description);
    }

    public void Update(string name, string? description)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), DepartmentConstants.NameMaxLength).Trim();
        Description = Check.Length(description.TrimToNull(), nameof(description), DepartmentConstants.DescriptionMaxLength);
    }
}
