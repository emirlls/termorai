using Volo.Abp.BlobStoring;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Termorai;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(AbpBlobStoringModule),
    typeof(TermoraiDomainSharedModule)
)]
public class TermoraiDomainModule : AbpModule
{
}
