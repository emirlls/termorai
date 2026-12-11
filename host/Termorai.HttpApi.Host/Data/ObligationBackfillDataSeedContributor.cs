using System.Threading.Tasks;
using Termorai.Obligations;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace Termorai.Data;

/// <summary>Derives the obligations of documents analysed before obligations existed, one workspace at a time.</summary>
public class ObligationBackfillDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ObligationBackfiller _obligationBackfiller;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ObligationBackfillDataSeedContributor(
        ITenantRepository tenantRepository,
        ObligationBackfiller obligationBackfiller,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        _tenantRepository = tenantRepository;
        _obligationBackfiller = obligationBackfiller;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId is not null)
        {
            return;
        }

        foreach (var tenant in await _tenantRepository.GetListAsync())
        {
            using (_currentTenant.Change(tenant.Id))
            {
                using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                await _obligationBackfiller.BackfillAsync();
                await unitOfWork.CompleteAsync();
            }
        }
    }
}
