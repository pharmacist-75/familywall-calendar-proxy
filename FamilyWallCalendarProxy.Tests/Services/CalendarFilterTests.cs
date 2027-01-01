using FamilyWallCalendarProxy.Services;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using NSubstitute;

namespace FamilyWallCalendarProxy.Tests.Services;

[TestFixture]
public sealed class CalendarFilterTests
{
    private ICalendarParticipantResolver _participantResolver = null!;
    private CalendarFilter _filter = null!;

    [SetUp]
    public void SetUp()
    {
        _participantResolver = Substitute.For<ICalendarParticipantResolver>();
        _filter = new(_participantResolver);
    }

    [Test]
    public void FilterByParticipant_WithMatchingEvents_ReturnsOnlyMatchingEvents()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Zahnarzt", "Lena");
        AddEvent(calendar, "2", "Kindergartenfest", "Daniel", "Emilia");
        AddEvent(calendar, "3", "Ausflug", "Lena", "Daniel");
        AddEvent(calendar, "4", "Unassigned");

        Calendar result = _filter.FilterByParticipant(calendar, "Lena");

        Assert.That(result.Events.Select(calendarEvent => calendarEvent.Uid), Is.EqualTo(new[] { "1", "3" }));
    }

    [TestCase("lena")]
    [TestCase("LENA")]
    [TestCase("  Lena  ")]
    public void FilterByParticipant_WithDifferentNameFormatting_ReturnsMatchingEvents(string participant)
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Zahnarzt", "Lena");

        Calendar result = _filter.FilterByParticipant(calendar, participant);

        Assert.That(result.Events, Has.Count.EqualTo(1));
    }

    [Test]
    public void FilterByParticipant_WithUnknownParticipant_ReturnsEmptyCalendar()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Zahnarzt", "Lena");

        Calendar result = _filter.FilterByParticipant(calendar, "Unknown");

        Assert.That(result.Events, Is.Empty);
    }

    [Test]
    public void FilterByParticipant_WithEmptyCalendar_ReturnsEmptyCalendar()
    {
        Calendar calendar = new();

        Calendar result = _filter.FilterByParticipant(calendar, "Lena");

        Assert.That(result.Events, Is.Empty);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void FilterByParticipant_WithInvalidParticipant_ThrowsArgumentException(string? participant)
    {
        Calendar calendar = new();

        Assert.Catch<ArgumentException>(() => _filter.FilterByParticipant(calendar, participant!));
    }

    [Test]
    public void FilterByParticipant_DoesNotModifyOriginalCalendar()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Zahnarzt", "Lena");
        AddEvent(calendar, "2", "Kindergartenfest", "Daniel");

        Calendar result = _filter.FilterByParticipant(calendar, "Lena");

        result.Events.Single().Summary = "Modified";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(calendar.Events, Has.Count.EqualTo(2));
            Assert.That(calendar.Events.Single(calendarEvent => calendarEvent.Uid == "1").Summary, Is.EqualTo("Zahnarzt"));
        }
    }

    [Test]
    public void FilterByParticipant_WithRecurringEvent_PreservesRecurrenceRule()
    {
        Calendar calendar = new();

        CalendarEvent calendarEvent = AddEvent(calendar, "1", "Training", "Lena");
        calendarEvent.RecurrenceRule = new RecurrencePattern(FrequencyType.Weekly, 2);

        Calendar result = _filter.FilterByParticipant(calendar, "Lena");

        RecurrenceRule? recurrenceRule = result.Events.Single().RecurrenceRule;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(recurrenceRule, Is.Not.Null);
            Assert.That(recurrenceRule?.Frequency, Is.EqualTo(FrequencyType.Weekly));
            Assert.That(recurrenceRule?.Interval, Is.EqualTo(2));
        }
    }

    private CalendarEvent AddEvent(Calendar calendar, string uid, string summary, params string[] participants)
    {
        CalendarEvent calendarEvent = new()
        {
            Uid = uid,
            Summary = summary
        };

        calendar.Events.Add(calendarEvent);

        _participantResolver.GetParticipants(Arg.Is<CalendarEvent>(candidate => candidate.Uid == uid)).Returns(participants);

        return calendarEvent;
    }

    [Test]
    public void FilterByParticipant_PreservesCalendarMetadata()
    {
        Calendar calendar = Calendar.Load("""
        BEGIN:VCALENDAR
        VERSION:2.0
        PRODID:-//FamilyWall//Calendar//EN
        X-WR-CALNAME:Family Calendar
        END:VCALENDAR
        """)!;

        AddEvent(calendar, "1", "Training", "Lena");

        Calendar result = _filter.FilterByParticipant(calendar, "Lena");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ProductId, Is.EqualTo(calendar.ProductId));
            Assert.That(result.Version, Is.EqualTo(calendar.Version));
            Assert.That(result.Properties.Get<string>("X-WR-CALNAME"), Is.EqualTo("Family Calendar"));
        }
    }

    [Test]
    public void FilterByParticipant_PreservesTimeZoneDefinitions()
    {
        Calendar calendar = Calendar.Load("""
        BEGIN:VCALENDAR
        VERSION:2.0
        PRODID:-//Test//EN
        BEGIN:VTIMEZONE
        TZID:Europe/Berlin
        BEGIN:STANDARD
        DTSTART:19701025T030000
        TZOFFSETFROM:+0200
        TZOFFSETTO:+0100
        RRULE:FREQ=YEARLY;BYMONTH=10;BYDAY=-1SU
        END:STANDARD
        BEGIN:DAYLIGHT
        DTSTART:19700329T020000
        TZOFFSETFROM:+0100
        TZOFFSETTO:+0200
        RRULE:FREQ=YEARLY;BYMONTH=3;BYDAY=-1SU
        END:DAYLIGHT
        END:VTIMEZONE
        BEGIN:VEVENT
        UID:1
        DTSTAMP:20270101T080000Z
        DTSTART;TZID=Europe/Berlin:20270101T100000
        DTEND;TZID=Europe/Berlin:20270101T110000
        SUMMARY:Training
        END:VEVENT
        END:VCALENDAR
        """)!;

        _participantResolver.GetParticipants(Arg.Any<CalendarEvent>()).Returns(new[] { "Lena" });

        Calendar result = _filter.FilterByParticipant(calendar, "Lena");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.TimeZones, Has.Count.EqualTo(1));
            Assert.That(result.TimeZones.Single().TzId, Is.EqualTo("Europe/Berlin"));
            Assert.That(result.Events.Single().DtStart!.TzId, Is.EqualTo("Europe/Berlin"));
            Assert.That(result.Events.Single().DtEnd!.TzId, Is.EqualTo("Europe/Berlin"));
        }
    }
}
