using Ical.Net;

namespace FamilyWallCalendarProxy.Services;

public interface ICalendarFilter
{
    Calendar FilterByParticipant(Calendar calendar, string participant);
}
