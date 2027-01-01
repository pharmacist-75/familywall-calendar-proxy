using Ical.Net;
using Ical.Net.CalendarComponents;

namespace FamilyWallCalendarProxy.Services;

public sealed class CalendarTitleEnricher(ICalendarParticipantResolver participantResolver) : ICalendarTitleEnricher
{
    public Calendar EnrichTitles(Calendar calendar)
    {
        Calendar result = calendar.Copy<Calendar>() ?? throw new InvalidOperationException("Failed to copy calendar.");

        foreach (CalendarEvent calendarEvent in result.Events)
        {
            IReadOnlyList<string> participants = participantResolver.GetParticipants(calendarEvent);

            if (participants.Count == 0)
            {
                continue;
            }

            calendarEvent.Summary = $"{calendarEvent.Summary} [{string.Join(", ", participants)}]".TrimStart();
        }

        return result;
    }
}
