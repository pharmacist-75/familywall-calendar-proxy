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

    [TestCase("/calendar.ics")]
    [TestCase("/calendar/Lena.ics")]
    public async Task GetCalendar_WhenFamilyWallIsUnavailable_ReturnsServiceUnavailable(string path)
    {
        _calendarService.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(new HttpRequestException("FamilyWall is unavailable.")));

        using HttpResponseMessage response = await _client.GetAsync(path);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    }

    [Test]
    public async Task GetCalendar_WhenFamilyWallRequestTimesOut_ReturnsServiceUnavailable()
    {
        _calendarService.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(new TaskCanceledException("Request timed out.")));

        using HttpResponseMessage response = await _client.GetAsync("/calendar.ics");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    }

    [Test]
    public async Task GetCalendar_WithInvalidCalendarData_ReturnsBadGateway()
    {
        _calendarService.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(new InvalidDataException("Invalid calendar data.")));

        using HttpResponseMessage response = await _client.GetAsync("/calendar.ics");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadGateway));
    }

    [Test]
    public async Task GetCalendar_WithUnexpectedException_ReturnsInternalServerError()
    {
        _calendarService.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(new InvalidOperationException("Unexpected error.")));

        using HttpResponseMessage response = await _client.GetAsync("/calendar.ics");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
    }

    [Test]
    public async Task GetCalendar_WithExceptionContainingSensitiveData_DoesNotExposeSensitiveData()
    {
        const string sensitiveUrl = "https://example.com/calendar.ics?token=secret-token";

        _calendarService.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(new HttpRequestException(sensitiveUrl)));

        using HttpResponseMessage response = await _client.GetAsync("/calendar.ics");

        string content = await response.Content.ReadAsStringAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(content, Does.Contain("FamilyWall calendar is unavailable."));
            Assert.That(content, Does.Not.Contain(sensitiveUrl));
            Assert.That(content, Does.Not.Contain("secret-token"));
        }
    }
}
