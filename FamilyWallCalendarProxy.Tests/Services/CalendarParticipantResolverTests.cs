using FamilyWallCalendarProxy.Services;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;

namespace FamilyWallCalendarProxy.Tests.Services;

[TestFixture]
public sealed class CalendarParticipantResolverTests
{
    private CalendarParticipantResolver _resolver = null!;

    [SetUp]
    public void SetUp()
    {
        _resolver = new();
    }

    [Test]
    public void GetParticipants_WithSingleAttendee_ReturnsAttendee()
    {
        CalendarEvent calendarEvent = new();
        calendarEvent.Attendees.Add(new Attendee { CommonName = "Lena" });

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Lena" }));
    }

    [Test]
    public void GetParticipants_WithMultipleAttendees_ReturnsAllAttendees()
    {
        CalendarEvent calendarEvent = new();
        calendarEvent.Attendees.Add(new Attendee { CommonName = "Daniel" });
        calendarEvent.Attendees.Add(new Attendee { CommonName = "Emilia" });

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Daniel", "Emilia" }));
    }

    [Test]
    public void GetParticipants_WithAttendeesAndOrganizer_IgnoresOrganizer()
    {
        CalendarEvent calendarEvent = new()
        {
            Organizer = new Organizer { CommonName = "Marco" }
        };

        calendarEvent.Attendees.Add(new Attendee { CommonName = "Joanna" });

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Joanna" }));
    }

    [Test]
    public void GetParticipants_WithoutAttendees_ReturnsOrganizer()
    {
        CalendarEvent calendarEvent = new()
        {
            Organizer = new Organizer { CommonName = "Marco" }
        };

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Marco" }));
    }

    [Test]
    public void GetParticipants_WithoutAttendeesAndOrganizer_ReturnsEmptyList()
    {
        CalendarEvent calendarEvent = new();

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void GetParticipants_WithDuplicateNames_ReturnsDistinctNames()
    {
        CalendarEvent calendarEvent = new();
        calendarEvent.Attendees.Add(new Attendee { CommonName = "Lena" });
        calendarEvent.Attendees.Add(new Attendee { CommonName = "lena" });
        calendarEvent.Attendees.Add(new Attendee { CommonName = "LENA" });

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Lena" }));
    }

    [Test]
    public void GetParticipants_WithWhitespace_TrimsNames()
    {
        CalendarEvent calendarEvent = new();
        calendarEvent.Attendees.Add(new Attendee { CommonName = "  Lena  " });

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Lena" }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GetParticipants_WithInvalidAttendeeName_ReturnsOrganizer(string? name)
    {
        CalendarEvent calendarEvent = new()
        {
            Organizer = new Organizer { CommonName = "Marco" }
        };

        calendarEvent.Attendees.Add(new Attendee { CommonName = name });

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Marco" }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GetParticipants_WithInvalidOrganizerName_ReturnsEmptyList(string? name)
    {
        CalendarEvent calendarEvent = new()
        {
            Organizer = new Organizer { CommonName = name }
        };

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void GetParticipants_WithValidAndInvalidAttendees_ReturnsOnlyValidAttendees()
    {
        CalendarEvent calendarEvent = new();
        calendarEvent.Attendees.Add(new Attendee { CommonName = "Lena" });
        calendarEvent.Attendees.Add(new Attendee { CommonName = " " });
        calendarEvent.Attendees.Add(new Attendee { CommonName = "Daniel" });

        IReadOnlyList<string> result = _resolver.GetParticipants(calendarEvent);

        Assert.That(result, Is.EqualTo(new[] { "Lena", "Daniel" }));
    }
}
