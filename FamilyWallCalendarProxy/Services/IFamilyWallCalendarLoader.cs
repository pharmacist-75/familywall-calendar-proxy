using Ical.Net;

namespace FamilyWallCalendarProxy.Services;

public interface IFamilyWallCalendarLoader
{
    Task<Calendar> GetCalendarAsync(CancellationToken cancellationToken = default);
}
