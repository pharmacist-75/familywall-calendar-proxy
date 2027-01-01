using Ical.Net;
using Ical.Net.CalendarComponents;

namespace FamilyWallCalendarProxy.Services;

public sealed class CalendarFilter(ICalendarParticipantResolver participantResolver) : ICalendarFilter
{
    public Calendar FilterByParticipant(Calendar calendar, string participant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(participant);

        Calendar result = calendar.Copy<Calendar>() ?? throw new InvalidOperationException("Failed to copy calendar.");

        List<CalendarEvent> excludedEvents = result.Events
            .Where(calendarEvent => !participantResolver.GetParticipants(calendarEvent).Contains(participant.Trim(), StringComparer.OrdinalIgnoreCase))
            .ToList();

        foreach (CalendarEvent calendarEvent in excludedEvents)
        {
            result.Events.Remove(calendarEvent);
        }

        return result;
    }
}
