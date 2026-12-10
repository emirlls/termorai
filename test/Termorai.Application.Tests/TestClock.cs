using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace Termorai;

/// <summary>The real clock moved forward by <see cref="Advance"/>, so retry backoffs can be waited out in tests.</summary>
[Dependency(ServiceLifetime.Singleton, ReplaceServices = true)]
[ExposeServices(typeof(IClock))]
public class TestClock : Clock
{
    private TimeSpan _offset;

    public TestClock(
        IOptions<AbpClockOptions> options,
        ICurrentTimezoneProvider currentTimezoneProvider,
        ITimezoneProvider timezoneProvider
    ) : base(options, currentTimezoneProvider, timezoneProvider)
    {
    }

    public override DateTime Now => base.Now + _offset;

    public void Advance(TimeSpan duration) => _offset += duration;
}
