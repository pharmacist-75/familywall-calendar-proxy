using Ical.Net.CalendarComponents;

namespace FamilyWallCalendarProxy.Services;

public interface ICalendarParticipantResolver
{
    IReadOnlyList<string> GetParticipants(CalendarEvent calendarEvent);
}
