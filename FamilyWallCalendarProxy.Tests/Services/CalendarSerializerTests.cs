using FamilyWallCalendarProxy.Services;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;

namespace FamilyWallCalendarProxy.Tests.Services;

[TestFixture]
public sealed class CalendarSerializerTests
{
    private CalendarSerializer _serializer = null!;

    [SetUp]
    public void SetUp()
    {
        _serializer = new();
    }

    [Test]
    public void Serialize_WithEmptyCalendar_ReturnsValidCalendar()
    {
        Calendar calendar = new();

        string result = _serializer.Serialize(calendar);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Does.StartWith("BEGIN:VCALENDAR"));
            Assert.That(result, Does.Contain("VERSION:2.0"));
            Assert.That(result.TrimEnd(), Does.EndWith("END:VCALENDAR"));
        }
    }

    [Test]
    public void Serialize_WithEvent_PreservesEventData()
    {
        Calendar calendar = new();

        calendar.Events.Add(new CalendarEvent
        {
            Uid = "test-event",
            Summary = "Zahnarzt [Lena]",
            DtStart = new CalDateTime(2027, 1, 4, 10, 0, 0),
            DtEnd = new CalDateTime(2027, 1, 4, 11, 0, 0)
        });

        string result = _serializer.Serialize(calendar);

        Calendar restoredCalendar = Calendar.Load(result)!;
        CalendarEvent restoredEvent = restoredCalendar.Events.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(restoredEvent.Uid, Is.EqualTo("test-event"));
            Assert.That(restoredEvent.Summary, Is.EqualTo("Zahnarzt [Lena]"));
            Assert.That(restoredEvent.DtStart, Is.EqualTo(calendar.Events.Single().DtStart));
            Assert.That(restoredEvent.DtEnd, Is.EqualTo(calendar.Events.Single().DtEnd));
        }
    }

    [TestCase("Frühstück [Joanna]")]
    [TestCase("Termin, Besprechung; Rückfrage")]
    [TestCase("First line\nSecond line")]
    [TestCase("Path\\File")]
    public void Serialize_WithSpecialCharacters_PreservesSummary(string summary)
    {
        Calendar calendar = new();

        calendar.Events.Add(new CalendarEvent
        {
            Uid = "test-event",
            Summary = summary
        });

        string result = _serializer.Serialize(calendar);

        Calendar restoredCalendar = Calendar.Load(result)!;

        Assert.That(restoredCalendar.Events.Single().Summary, Is.EqualTo(summary));
    }

    [Test]
    public void Serialize_WithRecurringEvent_PreservesRecurrenceRule()
    {
        Calendar calendar = new();

        calendar.Events.Add(new CalendarEvent
        {
            Uid = "test-event",
            Summary = "Training",
            DtStart = new CalDateTime(2027, 1, 4, 10, 0, 0),
            RecurrenceRule = new RecurrencePattern(FrequencyType.Weekly, 2)
        });

        string result = _serializer.Serialize(calendar);

        Calendar restoredCalendar = Calendar.Load(result)!;
        RecurrenceRule? recurrenceRule = restoredCalendar.Events.Single().RecurrenceRule;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(recurrenceRule, Is.Not.Null);
            Assert.That(recurrenceRule?.Frequency, Is.EqualTo(FrequencyType.Weekly));
            Assert.That(recurrenceRule?.Interval, Is.EqualTo(2));
        }
    }

    [Test]
    public void Serialize_WithParticipants_PreservesParticipantData()
    {
        Calendar calendar = Calendar.Load("""
            BEGIN:VCALENDAR
            VERSION:2.0
            PRODID:-//Test//EN
            BEGIN:VEVENT
            UID:test-event
            DTSTAMP:20270101T080000Z
            DTSTART:20270104T100000Z
            SUMMARY:Training
            ORGANIZER;CN=Joanna:mailto:joanna@example.com
            ATTENDEE;ROLE=REQ-PARTICIPANT;CN=Lena:mailto:lena@example.com
            END:VEVENT
            END:VCALENDAR
            """)!;

        string result = _serializer.Serialize(calendar);

        Calendar restoredCalendar = Calendar.Load(result)!;
        CalendarEvent restoredEvent = restoredCalendar.Events.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(restoredEvent.Organizer?.CommonName, Is.EqualTo("Joanna"));
            Assert.That(restoredEvent.Attendees.Single().CommonName, Is.EqualTo("Lena"));
        }
    }

    [Test]
    public void Serialize_WithTimeZone_PreservesTimeZoneInformation()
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
        UID:test-event
        DTSTAMP:20270101T080000Z
        DTSTART;TZID=Europe/Berlin:20270104T100000
        DTEND;TZID=Europe/Berlin:20270104T110000
        SUMMARY:Training
        END:VEVENT
        END:VCALENDAR
        """)!;

        string result = _serializer.Serialize(calendar);

        Calendar restoredCalendar = Calendar.Load(result)!;
        CalendarEvent restoredEvent = restoredCalendar.Events.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(restoredCalendar.TimeZones, Has.Count.EqualTo(1));
            Assert.That(restoredCalendar.TimeZones.Single().TzId, Is.EqualTo("Europe/Berlin"));
            Assert.That(restoredEvent.DtStart!.TzId, Is.EqualTo("Europe/Berlin"));
            Assert.That(restoredEvent.DtEnd!.TzId, Is.EqualTo("Europe/Berlin"));
            Assert.That(restoredEvent.DtStart, Is.EqualTo(calendar.Events.Single().DtStart));
            Assert.That(restoredEvent.DtEnd, Is.EqualTo(calendar.Events.Single().DtEnd));
        }
    }

    [Test]
    public void Serialize_WithAllDayEvent_PreservesDateInformation()
    {
        Calendar calendar = new();

        calendar.Events.Add(new CalendarEvent
        {
            Uid = "test-event",
            Summary = "Birthday",
            DtStart = new CalDateTime(2027, 1, 4),
            DtEnd = new CalDateTime(2027, 1, 5)
        });

        string result = _serializer.Serialize(calendar);

        Calendar restoredCalendar = Calendar.Load(result)!;
        CalendarEvent restoredEvent = restoredCalendar.Events.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(restoredEvent.IsAllDay, Is.True);
            Assert.That(restoredEvent.DtStart, Is.EqualTo(calendar.Events.Single().DtStart));
            Assert.That(restoredEvent.DtEnd, Is.EqualTo(calendar.Events.Single().DtEnd));
            Assert.That(result, Does.Contain("DTSTART;VALUE=DATE:20270104"));
            Assert.That(result, Does.Contain("DTEND;VALUE=DATE:20270105"));
        }
    }
}
