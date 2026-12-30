using System.Runtime.Serialization;
using Ical.Net;

namespace FamilyWallCalendarProxy.Services;

public sealed class FamilyWallCalendarService(IFamilyWallCalendarSource calendarSource) : IFamilyWallCalendarService
{
    public async Task<Calendar> GetCalendarAsync(CancellationToken cancellationToken = default)
    {
        string content = await calendarSource.GetCalendarAsync(cancellationToken);

        try
        {
            return Calendar.Load(content) ?? throw new InvalidDataException("No valid iCalendar data found.");
        }
        catch (SerializationException exception)
        {
            throw new InvalidDataException("Failed to parse iCalendar data.", exception);
        }
    }
}
