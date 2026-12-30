using FamilyWallCalendarProxy.Services;
using Ical.Net;
using Ical.Net.CalendarComponents;
using NSubstitute;
using System.Runtime.Serialization;

namespace FamilyWallCalendarProxy.Tests.Services;

[TestFixture]
public sealed class FamilyWallCalendarServiceTests
{
    private const string CalendarContent = """
        BEGIN:VCALENDAR
        VERSION:2.0
        PRODID:-//FamilyWallCalendarProxy//Tests//EN
        BEGIN:VEVENT
        UID:test-event-1
        DTSTAMP:20261230T100000Z
        DTSTART:20270105T090000Z
        DTEND:20270105T100000Z
        SUMMARY:Dentist
        ORGANIZER;CN=Joanna:joanna@example.com
        ATTENDEE;ROLE=REQ-PARTICIPANT;CN=Joanna:joanna@example.com
        ATTENDEE;ROLE=REQ-PARTICIPANT;CN=Daniel:daniel@example.com
        END:VEVENT
        END:VCALENDAR
        """;

    [Test]
    public async Task GetCalendarAsync_ParsesEventWithParticipants()
    {
        IFamilyWallCalendarSource source = Substitute.For<IFamilyWallCalendarSource>();

        source.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(CalendarContent);

        FamilyWallCalendarService service = new(source);

        Calendar calendar = await service.GetCalendarAsync();

        Assert.That(calendar.Events, Has.Count.EqualTo(1));

        CalendarEvent calendarEvent = calendar.Events.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(calendarEvent.Summary, Is.EqualTo("Dentist"));

            Assert.That(calendarEvent.Organizer?.CommonName, Is.EqualTo("Joanna"));

            Assert.That(calendarEvent.Attendees.Select(a => a.CommonName), Is.EquivalentTo(new[] { "Joanna", "Daniel" }));
        }
    }

    [Test]
    public async Task GetCalendarAsync_ParsesEmptyCalendar()
    {
        const string content = """
        BEGIN:VCALENDAR
        VERSION:2.0
        PRODID:-//FamilyWallCalendarProxy//Tests//EN
        END:VCALENDAR
        """;

        IFamilyWallCalendarSource source = Substitute.For<IFamilyWallCalendarSource>();
        source.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(content);

        FamilyWallCalendarService service = new(source);

        Calendar calendar = await service.GetCalendarAsync();

        Assert.That(calendar.Events, Is.Empty);
    }

    [Test]
    public async Task GetCalendarAsync_ParsesEventWithoutParticipants()
    {
        const string content = """
        BEGIN:VCALENDAR
        VERSION:2.0
        PRODID:-//FamilyWallCalendarProxy//Tests//EN
        BEGIN:VEVENT
        UID:test-event-2
        DTSTAMP:20261230T100000Z
        DTSTART:20270105T090000Z
        DTEND:20270105T100000Z
        SUMMARY:Unassigned event
        END:VEVENT
        END:VCALENDAR
        """;

        IFamilyWallCalendarSource source = Substitute.For<IFamilyWallCalendarSource>();
        source.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(content);

        FamilyWallCalendarService service = new(source);

        Calendar calendar = await service.GetCalendarAsync();

        CalendarEvent calendarEvent = calendar.Events.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(calendarEvent.Organizer, Is.Null);
            Assert.That(calendarEvent.Attendees, Is.Empty);
        }
    }

    [Test]
    public async Task GetCalendarAsync_PreservesRecurrenceRules()
    {
        const string content = """
        BEGIN:VCALENDAR
        VERSION:2.0
        PRODID:-//FamilyWallCalendarProxy//Tests//EN
        BEGIN:VEVENT
        UID:test-event-3
        DTSTAMP:20261230T100000Z
        DTSTART:20270105T090000Z
        DTEND:20270105T100000Z
        SUMMARY:Weekly appointment
        RRULE:FREQ=WEEKLY;COUNT=10
        END:VEVENT
        END:VCALENDAR
        """;

        IFamilyWallCalendarSource source = Substitute.For<IFamilyWallCalendarSource>();
        source.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(content);

        FamilyWallCalendarService service = new(source);

        Calendar calendar = await service.GetCalendarAsync();

        CalendarEvent calendarEvent = calendar.Events.Single();

        Assert.That(calendarEvent.RecurrenceRule, Is.Not.Null);
        Assert.That(calendarEvent.RecurrenceRule?.Count, Is.EqualTo(10));
    }

    [Test]
    public void GetCalendarAsync_WhenContentIsInvalid_ThrowsException()
    {
        IFamilyWallCalendarSource source = Substitute.For<IFamilyWallCalendarSource>();
        source.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns("Invalid calendar content");

        FamilyWallCalendarService service = new(source);

        InvalidDataException? exception = Assert.ThrowsAsync<InvalidDataException>(async () => await service.GetCalendarAsync());

        Assert.That(exception?.InnerException, Is.TypeOf<SerializationException>());
    }

    [Test]
    public async Task GetCalendarAsync_ForwardsCancellationToken()
    {
        using CancellationTokenSource cancellation = new();

        IFamilyWallCalendarSource source = Substitute.For<IFamilyWallCalendarSource>();
        source.GetCalendarAsync(cancellation.Token).Returns(CalendarContent);

        FamilyWallCalendarService service = new(source);

        await service.GetCalendarAsync(cancellation.Token);

        await source.Received(1).GetCalendarAsync(cancellation.Token);
    }

    [Test]
    public void GetCalendarAsync_WhenSourceFails_PropagatesException()
    {
        HttpRequestException exception = new("Calendar source unavailable.");

        IFamilyWallCalendarSource source = Substitute.For<IFamilyWallCalendarSource>();
        source.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<string>(exception));

        FamilyWallCalendarService service = new(source);

        HttpRequestException? result = Assert.ThrowsAsync<HttpRequestException>(async () => await service.GetCalendarAsync());

        Assert.That(result, Is.SameAs(exception));
    }
}
