using Termorai.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Termorai;

public abstract class TermoraiController : AbpControllerBase
{
    protected TermoraiController()
    {
        LocalizationResource = typeof(TermoraiResource);
    }
}
