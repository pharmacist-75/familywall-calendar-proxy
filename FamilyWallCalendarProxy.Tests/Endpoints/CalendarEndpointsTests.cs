using System.Net;
using FamilyWallCalendarProxy.Services;
using Ical.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;

namespace FamilyWallCalendarProxy.Tests.Endpoints;

[TestFixture]
public sealed class CalendarEndpointsTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private IFamilyWallCalendarService _calendarService = null!;

    [SetUp]
    public void SetUp()
    {
        _calendarService = Substitute.For<IFamilyWallCalendarService>();
        _calendarService.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(_ => CreateCalendar());

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("FamilyWall:CalendarUrl", "https://example.com/calendar.ics");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IFamilyWallCalendarService>();
                services.AddSingleton(_calendarService);
            });
        });

        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task GetCombinedCalendar_ReturnsValidICalendar()
    {
        using HttpResponseMessage response = await _client.GetAsync("/calendar.ics");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/calendar"));
            Assert.That(response.Content.Headers.ContentType?.CharSet, Is.EqualTo("utf-8"));
        }

        string content = await response.Content.ReadAsStringAsync();

        Assert.That(Calendar.Load(content), Is.Not.Null);
    }

    [Test]
    public async Task GetCombinedCalendar_ReturnsAllEventsWithEnrichedTitles()
    {
        Calendar calendar = await GetCalendarAsync("/calendar.ics");

        string[] summaries = calendar.Events.Select(calendarEvent => calendarEvent.Summary).ToArray();

        Assert.That(summaries, Is.EquivalentTo(new[]
        {
            "Zahnarzt [Lena]",
            "Kindergartenfest [Daniel, Emilia]",
            "Familienfeier [Joanna]",
            "Feiertag"
        }));
    }

    [TestCase("Lena", "Zahnarzt")]
    [TestCase("Daniel", "Kindergartenfest")]
    [TestCase("Emilia", "Kindergartenfest")]
    [TestCase("Joanna", "Familienfeier")]
    [TestCase("daniel", "Kindergartenfest")]
    [TestCase("DANIEL", "Kindergartenfest")]
    public async Task GetParticipantCalendar_ReturnsMatchingEventsWithOriginalTitles(string participant, string expectedSummary)
    {
        Calendar calendar = await GetCalendarAsync($"/calendar/{participant}.ics");

        Assert.That(calendar.Events.Select(calendarEvent => calendarEvent.Summary), Is.EqualTo(new[] { expectedSummary }));
    }

    [Test]
    public async Task GetParticipantCalendar_WithUnknownParticipant_ReturnsEmptyCalendar()
    {
        Calendar calendar = await GetCalendarAsync("/calendar/Unknown.ics");

        Assert.That(calendar.Events, Is.Empty);
    }

    [Test]
    public async Task GetParticipantCalendar_ReturnsCorrectContentType()
    {
        using HttpResponseMessage response = await _client.GetAsync("/calendar/Lena.ics");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/calendar"));
            Assert.That(response.Content.Headers.ContentType?.CharSet, Is.EqualTo("utf-8"));
        }
    }

    private async Task<Calendar> GetCalendarAsync(string path)
    {
        using HttpResponseMessage response = await _client.GetAsync(path);

        response.EnsureSuccessStatusCode();

        string content = await response.Content.ReadAsStringAsync();

        return Calendar.Load(content) ?? throw new InvalidOperationException("Failed to parse calendar response.");
    }

    private static Calendar CreateCalendar()
    {
        return Calendar.Load("""
            BEGIN:VCALENDAR
            VERSION:2.0
            PRODID:-//Test//EN
            BEGIN:VEVENT
            UID:event-1
            DTSTAMP:20270101T080000Z
            DTSTART:20270104T100000Z
            SUMMARY:Zahnarzt
            ORGANIZER;CN=Joanna:mailto:joanna@example.com
            ATTENDEE;CN=Lena:mailto:lena@example.com
            END:VEVENT
            BEGIN:VEVENT
            UID:event-2
            DTSTAMP:20270101T080000Z
            DTSTART:20270105T100000Z
            SUMMARY:Kindergartenfest
            ATTENDEE;CN=Daniel:mailto:daniel@example.com
            ATTENDEE;CN=Emilia:mailto:emilia@example.com
            END:VEVENT
            BEGIN:VEVENT
            UID:event-3
            DTSTAMP:20270101T080000Z
            DTSTART:20270106T100000Z
            SUMMARY:Familienfeier
            ORGANIZER;CN=Joanna:mailto:joanna@example.com
            END:VEVENT
            BEGIN:VEVENT
            UID:event-4
            DTSTAMP:20270101T080000Z
            DTSTART;VALUE=DATE:20270106
            SUMMARY:Feiertag
            END:VEVENT
            END:VCALENDAR
            """)!;
    }
}
