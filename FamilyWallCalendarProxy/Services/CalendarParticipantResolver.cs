using Ical.Net.CalendarComponents;

namespace FamilyWallCalendarProxy.Services;

public sealed class CalendarParticipantResolver : ICalendarParticipantResolver
{
    public IReadOnlyList<string> GetParticipants(CalendarEvent calendarEvent)
    {
        List<string> participants = calendarEvent.Attendees
            .Select(attendee => attendee.CommonName)
            .OfType<string>()
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (participants.Count == 0 && !string.IsNullOrWhiteSpace(calendarEvent.Organizer?.CommonName))
        {
            participants.Add(calendarEvent.Organizer.CommonName.Trim());
        }

        return participants;
    }
}
