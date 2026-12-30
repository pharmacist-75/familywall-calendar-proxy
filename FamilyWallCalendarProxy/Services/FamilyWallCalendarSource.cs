using FamilyWallCalendarProxy.Configuration;
using Microsoft.Extensions.Options;

namespace FamilyWallCalendarProxy.Services;

public sealed class FamilyWallCalendarSource(HttpClient httpClient, IOptions<FamilyWallOptions> options) : IFamilyWallCalendarSource
{
    public Task<string> GetCalendarAsync(CancellationToken cancellationToken = default)
    {
        return httpClient.GetStringAsync(options.Value.CalendarUrl, cancellationToken);
    }
}
