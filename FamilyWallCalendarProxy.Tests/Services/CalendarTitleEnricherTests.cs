using FamilyWallCalendarProxy.Services;
using Ical.Net;
using Ical.Net.CalendarComponents;
using NSubstitute;

namespace FamilyWallCalendarProxy.Tests.Services;

[TestFixture]
public sealed class CalendarTitleEnricherTests
{
    private ICalendarParticipantResolver _participantResolver = null!;
    private CalendarTitleEnricher _enricher = null!;

    [SetUp]
    public void SetUp()
    {
        _participantResolver = Substitute.For<ICalendarParticipantResolver>();
        _enricher = new(_participantResolver);
    }

    [Test]
    public void EnrichTitles_WithSingleParticipant_AppendsParticipant()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Zahnarzt", "Lena");

        Calendar result = _enricher.EnrichTitles(calendar);

        Assert.That(result.Events.Single().Summary, Is.EqualTo("Zahnarzt [Lena]"));
    }

    [Test]
    public void EnrichTitles_WithMultipleParticipants_AppendsAllParticipants()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Kindergartenfest", "Daniel", "Emilia");

        Calendar result = _enricher.EnrichTitles(calendar);

        Assert.That(result.Events.Single().Summary, Is.EqualTo("Kindergartenfest [Daniel, Emilia]"));
    }

    [Test]
    public void EnrichTitles_WithoutParticipants_PreservesTitle()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Müllabfuhr");

        Calendar result = _enricher.EnrichTitles(calendar);

        Assert.That(result.Events.Single().Summary, Is.EqualTo("Müllabfuhr"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void EnrichTitles_WithoutTitle_UsesParticipantsAsTitle(string? summary)
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", summary, "Lena");

        Calendar result = _enricher.EnrichTitles(calendar);

        Assert.That(result.Events.Single().Summary, Is.EqualTo("[Lena]"));
    }

    [Test]
    public void EnrichTitles_WithEmptyCalendar_ReturnsEmptyCalendar()
    {
        Calendar calendar = new();

        Calendar result = _enricher.EnrichTitles(calendar);

        Assert.That(result.Events, Is.Empty);
    }

    [Test]
    public void EnrichTitles_WithMultipleEvents_EnrichesEachEventIndividually()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Zahnarzt", "Lena");
        AddEvent(calendar, "2", "Kindergartenfest", "Daniel", "Emilia");
        AddEvent(calendar, "3", "Müllabfuhr");

        Calendar result = _enricher.EnrichTitles(calendar);

        Assert.That(result.Events.Select(calendarEvent => calendarEvent.Summary),
            Is.EqualTo(new[] { "Zahnarzt [Lena]", "Kindergartenfest [Daniel, Emilia]", "Müllabfuhr" }));
    }

    [Test]
    public void EnrichTitles_DoesNotModifyOriginalCalendar()
    {
        Calendar calendar = new();

        AddEvent(calendar, "1", "Zahnarzt", "Lena");

        Calendar result = _enricher.EnrichTitles(calendar);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.SameAs(calendar));
            Assert.That(result.Events.Single().Summary, Is.EqualTo("Zahnarzt [Lena]"));
            Assert.That(calendar.Events.Single().Summary, Is.EqualTo("Zahnarzt"));
        }
    }

    private void AddEvent(Calendar calendar, string uid, string? summary, params string[] participants)
    {
        CalendarEvent calendarEvent = new()
        {
            Uid = uid,
            Summary = summary
        };

        calendar.Events.Add(calendarEvent);

        _participantResolver.GetParticipants(Arg.Is<CalendarEvent>(candidate => candidate.Uid == uid)).Returns(participants);
    }
}
