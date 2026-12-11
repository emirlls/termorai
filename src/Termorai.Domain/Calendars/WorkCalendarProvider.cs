using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Repositories.Holidays;
using Volo.Abp.DependencyInjection;

namespace Termorai.Calendars;

/// <summary>The current workspace's business-day calendar.</summary>
public class WorkCalendarProvider : ITransientDependency
{
    private readonly IHolidayRepository _holidayRepository;

    public WorkCalendarProvider(IHolidayRepository holidayRepository)
    {
        _holidayRepository = holidayRepository;
    }

    public async Task<WorkCalendar> GetAsync(CancellationToken cancellationToken = default)
    {
        var holidays = await _holidayRepository.GetOrderedListAsync(cancellationToken: cancellationToken);
        return holidays.Count == 0 ? WorkCalendar.WeekendsOnly : new WorkCalendar(holidays.Select(h => h.Date));
    }
}
