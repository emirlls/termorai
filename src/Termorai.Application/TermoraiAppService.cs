using Termorai.Localization;
using Volo.Abp.Application.Services;

namespace Termorai;

public abstract class TermoraiAppService : ApplicationService
{
    protected TermoraiAppService()
    {
        LocalizationResource = typeof(TermoraiResource);
        ObjectMapperContext = typeof(TermoraiApplicationModule);
    }
}
