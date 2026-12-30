using FamilyWallCalendarProxy.Configuration;
using Ical.Net;
using Microsoft.Extensions.Options;

namespace FamilyWallCalendarProxy.Services;

public sealed class FamilyWallCalendarCache(IFamilyWallCalendarLoader calendarLoader, IOptions<FamilyWallOptions> options, TimeProvider timeProvider) : IFamilyWallCalendarLoader
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly TimeSpan _refreshInterval = TimeSpan.FromMinutes(options.Value.RefreshIntervalMinutes);

    private Calendar? _calendar;
    private DateTimeOffset _lastRefresh;

    public async Task<Calendar> GetCalendarAsync(CancellationToken cancellationToken = default)
    {
        await _refreshLock.WaitAsync(cancellationToken);

        try
        {
            if (_calendar is not null && timeProvider.GetUtcNow() - _lastRefresh < _refreshInterval)
            {
                return _calendar;
            }

            Calendar calendar = await calendarLoader.GetCalendarAsync(cancellationToken);

            _calendar = calendar;
            _lastRefresh = timeProvider.GetUtcNow();

            return calendar;
        }
        finally
        {
            _refreshLock.Release();
        }
    }
}
