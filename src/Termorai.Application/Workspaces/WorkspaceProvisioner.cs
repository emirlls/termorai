using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Managers.Risks;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;

namespace Termorai.Workspaces;

/// <summary>
/// Opens a new workspace: a tenant with a unique name and the default risk rules. Who gets in first (an invited
/// administrator or the user who created it) is up to the caller.
/// </summary>
public class WorkspaceProvisioner : ITransientDependency
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantManager _tenantManager;
    private readonly RiskManager _riskManager;
    private readonly ICurrentTenant _currentTenant;

    public WorkspaceProvisioner(
        ITenantRepository tenantRepository,
        ITenantManager tenantManager,
        RiskManager riskManager,
        ICurrentTenant currentTenant
    )
    {
        _tenantRepository = tenantRepository;
        _tenantManager = tenantManager;
        _riskManager = riskManager;
        _currentTenant = currentTenant;
    }

    public async Task<Tenant> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var trimmed = name.Trim();
        Tenant tenant;
        using (_currentTenant.Change(null))
        {
            if (await _tenantRepository.FindByNameAsync(trimmed, includeDetails: false, cancellationToken) is not null)
            {
                throw new BusinessException(ExceptionCodes.Platform.WorkspaceNameTaken);
            }

            tenant = await _tenantManager.CreateAsync(trimmed);
            await _tenantRepository.InsertAsync(tenant, autoSave: true, cancellationToken);
        }

        using (_currentTenant.Change(tenant.Id))
        {
            await _riskManager.SeedDefaultsAsync(tenant.Id, cancellationToken);
        }

        return tenant;
    }
}
