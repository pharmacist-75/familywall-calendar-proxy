using Ical.Net;

namespace FamilyWallCalendarProxy.Services;

public sealed class CalendarSerializer : ICalendarSerializer
{
    public string Serialize(Calendar calendar)
    {
        Ical.Net.Serialization.CalendarSerializer serializer = new();

        return serializer.SerializeToString(calendar) ?? throw new InvalidOperationException("Failed to serialize calendar.");
    }
}
