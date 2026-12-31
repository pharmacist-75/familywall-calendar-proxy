using FamilyWallCalendarProxy.Configuration;
using Ical.Net;
using Microsoft.Extensions.Options;

namespace FamilyWallCalendarProxy.Services;

public sealed class FamilyWallCalendarCache(IFamilyWallCalendarLoader calendarLoader, IOptions<FamilyWallOptions> options, TimeProvider timeProvider, ILogger<FamilyWallCalendarCache> logger) : IFamilyWallCalendarService
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly TimeSpan _refreshInterval = TimeSpan.FromMinutes(options.Value.RefreshIntervalMinutes);
    private readonly TimeSpan _retryInterval = TimeSpan.FromSeconds(options.Value.RetryIntervalSeconds);

    private Calendar? _calendar;
    private DateTimeOffset _nextRefresh;

    public async Task<Calendar> GetCalendarAsync(CancellationToken cancellationToken = default)
    {
        await _refreshLock.WaitAsync(cancellationToken);

        try
        {
            if (_calendar is not null && timeProvider.GetUtcNow() < _nextRefresh)
            {
                logger.LogDebug("Serving cached calendar.");
                return CopyCalendar(_calendar);
            }

            try
            {
                Calendar calendar = await calendarLoader.GetCalendarAsync(cancellationToken);

                _calendar = calendar;
                _nextRefresh = timeProvider.GetUtcNow() + _refreshInterval;

                logger.LogDebug("Calendar cache refreshed successfully.");

                return CopyCalendar(calendar);
            }
            catch (Exception exception) when (_calendar is not null && !cancellationToken.IsCancellationRequested && exception is HttpRequestException or InvalidDataException or OperationCanceledException)
            {
                _nextRefresh = timeProvider.GetUtcNow() + _retryInterval;

                logger.LogWarning("Calendar refresh failed ({ExceptionType}). Serving cached calendar. Retry after {RetryInterval}.", exception.GetType().Name, _retryInterval);

                return CopyCalendar(_calendar); ;
            }
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static Calendar CopyCalendar(Calendar calendar)
    {
        return calendar.Copy<Calendar>() ?? throw new InvalidOperationException("Failed to copy calendar.");
    }
}
