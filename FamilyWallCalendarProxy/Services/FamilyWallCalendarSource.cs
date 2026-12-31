using FamilyWallCalendarProxy.Configuration;
using Microsoft.Extensions.Options;

namespace FamilyWallCalendarProxy.Services;

public sealed class FamilyWallCalendarSource(IHttpClientFactory httpClientFactory, IOptions<FamilyWallOptions> options) : IFamilyWallCalendarSource
{
    public const string HttpClientName = "FamilyWall";

    public async Task<string> GetCalendarAsync(CancellationToken cancellationToken = default)
    {
        using HttpClient httpClient = httpClientFactory.CreateClient(HttpClientName);

        return await httpClient.GetStringAsync(options.Value.CalendarUrl, cancellationToken);
    }
}
