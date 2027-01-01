using FamilyWallCalendarProxy.Services;
using Ical.Net;

namespace FamilyWallCalendarProxy.Endpoints;

public static class CalendarEndpoints
{
    public static void MapCalendarEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/calendar.ics", GetCombinedCalendarAsync);
        endpoints.MapGet("/calendar/{participant}.ics", GetParticipantCalendarAsync);
    }

    private static async Task<IResult> GetCombinedCalendarAsync(IFamilyWallCalendarService calendarService, ICalendarTitleEnricher titleEnricher, ICalendarSerializer serializer, CancellationToken cancellationToken)
    {
        Calendar calendar = await calendarService.GetCalendarAsync(cancellationToken);
        Calendar enrichedCalendar = titleEnricher.EnrichTitles(calendar);

        return Results.Text(serializer.Serialize(enrichedCalendar), "text/calendar; charset=utf-8");
    }

    private static async Task<IResult> GetParticipantCalendarAsync(string participant, IFamilyWallCalendarService calendarService, ICalendarFilter calendarFilter, ICalendarSerializer serializer, CancellationToken cancellationToken)
    {
        Calendar calendar = await calendarService.GetCalendarAsync(cancellationToken);
        Calendar filteredCalendar = calendarFilter.FilterByParticipant(calendar, participant);

        return Results.Text(serializer.Serialize(filteredCalendar), "text/calendar; charset=utf-8");
    }
}
