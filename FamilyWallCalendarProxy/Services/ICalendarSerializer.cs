using Ical.Net;

namespace FamilyWallCalendarProxy.Services;

public interface ICalendarSerializer
{
    string Serialize(Calendar calendar);
}
