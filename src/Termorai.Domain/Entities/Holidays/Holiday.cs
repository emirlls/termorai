using System;
using Termorai.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Holidays;

/// <summary>A day off in the workspace: due dates kept to business days move off it.</summary>
public class Holiday : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public DateOnly Date { get; private set; }
    public string Name { get; private set; } = default!;

    protected Holiday()
    {
    }

    public Holiday(Guid id, Guid tenantId, DateOnly date, string name) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        Date = date;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), HolidayConstants.NameMaxLength).Trim();
    }
}
