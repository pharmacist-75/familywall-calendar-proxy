using Ical.Net;

namespace FamilyWallCalendarProxy.Services;

public interface ICalendarTitleEnricher
{
    Calendar EnrichTitles(Calendar calendar);
}
