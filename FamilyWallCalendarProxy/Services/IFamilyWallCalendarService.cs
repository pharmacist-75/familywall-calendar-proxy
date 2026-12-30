using Ical.Net;

namespace FamilyWallCalendarProxy.Services;

public interface IFamilyWallCalendarService 
{
    Task<Calendar> GetCalendarAsync(CancellationToken cancellationToken = default);
}
