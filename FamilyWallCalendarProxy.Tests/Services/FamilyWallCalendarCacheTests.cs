using FamilyWallCalendarProxy.Configuration;
using FamilyWallCalendarProxy.Services;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace FamilyWallCalendarProxy.Tests.Services;

[TestFixture]
public sealed class FamilyWallCalendarCacheTests
{
    private IFamilyWallCalendarLoader _calendarLoader = null!;
    private FakeTimeProvider _timeProvider = null!;
    private FamilyWallCalendarCache _cache = null!;

    [SetUp]
    public void SetUp()
    {
        _calendarLoader = Substitute.For<IFamilyWallCalendarLoader>();
        _timeProvider = new();

        FamilyWallOptions options = new()
        {
            RefreshIntervalMinutes = 15
        };

        _cache = new(_calendarLoader, Options.Create(options), _timeProvider, NullLogger<FamilyWallCalendarCache>.Instance);
    }

    [Test]
    public async Task GetCalendarAsync_OnFirstRequest_LoadsCalendar()
    {
        Calendar calendar = new();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        Calendar result = await _cache.GetCalendarAsync();

        Assert.That(result, Is.EqualTo(calendar));

        await _calendarLoader.Received(1).GetCalendarAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetCalendarAsync_BeforeExpiration_ReturnsCachedCalendar()
    {
        Calendar calendar = new();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        Calendar first = await _cache.GetCalendarAsync();

        _timeProvider.Advance(TimeSpan.FromMinutes(14));

        Calendar second = await _cache.GetCalendarAsync();

        Assert.That(second, Is.EqualTo(first));

        await _calendarLoader.Received(1).GetCalendarAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetCalendarAsync_AtExpiration_RefreshesCalendar()
    {
        Calendar firstCalendar = new();
        Calendar secondCalendar = new();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(firstCalendar, secondCalendar);

        Calendar first = await _cache.GetCalendarAsync();

        _timeProvider.Advance(TimeSpan.FromMinutes(15));

        Calendar second = await _cache.GetCalendarAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(firstCalendar));
            Assert.That(second, Is.EqualTo(secondCalendar));
        }

        await _calendarLoader.Received(2).GetCalendarAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public void GetCalendarAsync_WhenInitialRequestFails_PropagatesException()
    {
        HttpRequestException exception = new("Calendar source unavailable.");

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(exception));

        HttpRequestException? result = Assert.ThrowsAsync<HttpRequestException>(async () => await _cache.GetCalendarAsync());

        Assert.That(result, Is.SameAs(exception));
    }

    [Test]
    public async Task GetCalendarAsync_WithConcurrentRequests_LoadsCalendarOnlyOnce()
    {
        Calendar calendar = new();

        TaskCompletionSource<Calendar> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(completion.Task);

        Task<Calendar> first = _cache.GetCalendarAsync();
        Task<Calendar> second = _cache.GetCalendarAsync();

        completion.SetResult(calendar);

        Calendar[] results = await Task.WhenAll(first, second);

        Assert.That(results, Is.All.EqualTo(calendar));

        await _calendarLoader.Received(1).GetCalendarAsync(Arg.Any<CancellationToken>());
    }

    [TestCase(typeof(HttpRequestException))]
    [TestCase(typeof(InvalidDataException))]
    [TestCase(typeof(TaskCanceledException))]
    public async Task GetCalendarAsync_WhenRefreshFails_ReturnsCachedCalendar(Type exceptionType)
    {
        Calendar calendar = new();
        Exception exception = (Exception)Activator.CreateInstance(exceptionType)!;

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        await _cache.GetCalendarAsync();

        _timeProvider.Advance(TimeSpan.FromMinutes(15));

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(exception));

        Calendar result = await _cache.GetCalendarAsync();

        Assert.That(result, Is.EqualTo(calendar));

        await _calendarLoader.Received(2).GetCalendarAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetCalendarAsync_AfterFailedRefresh_RetriesAtRetryInterval()
    {
        Calendar firstCalendar = new();
        Calendar secondCalendar = new();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(firstCalendar);

        await _cache.GetCalendarAsync();

        _timeProvider.Advance(TimeSpan.FromMinutes(15));

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(new HttpRequestException()));

        await _cache.GetCalendarAsync();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(secondCalendar);

        _timeProvider.Advance(TimeSpan.FromSeconds(59));

        Calendar beforeRetry = await _cache.GetCalendarAsync();

        Assert.That(beforeRetry, Is.EqualTo(firstCalendar));

        await _calendarLoader.Received(2).GetCalendarAsync(Arg.Any<CancellationToken>());

        _timeProvider.Advance(TimeSpan.FromSeconds(1));

        Calendar afterRetry = await _cache.GetCalendarAsync();

        Assert.That(afterRetry, Is.EqualTo(secondCalendar));

        await _calendarLoader.Received(3).GetCalendarAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetCalendarAsync_WhenRefreshIsCancelled_PropagatesCancellation()
    {
        Calendar calendar = new();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        await _cache.GetCalendarAsync();

        _timeProvider.Advance(TimeSpan.FromMinutes(15));

        using CancellationTokenSource cancellation = new();

        _calendarLoader.GetCalendarAsync(cancellation.Token).Returns(_ =>
        {
            cancellation.Cancel();

            return Task.FromCanceled<Calendar>(cancellation.Token);
        });

        Assert.CatchAsync<OperationCanceledException>(async () => await _cache.GetCalendarAsync(cancellation.Token));

        await _calendarLoader.Received(1).GetCalendarAsync(cancellation.Token);
    }

    [Test]
    public async Task GetCalendarAsync_WhenUnexpectedErrorOccurs_PropagatesException()
    {
        Calendar calendar = new();
        InvalidOperationException exception = new("Unexpected error.");

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        await _cache.GetCalendarAsync();

        _timeProvider.Advance(TimeSpan.FromMinutes(15));

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<Calendar>(exception));

        InvalidOperationException? result = Assert.ThrowsAsync<InvalidOperationException>(async () => await _cache.GetCalendarAsync());

        Assert.That(result, Is.SameAs(exception));
    }

    [Test]
    public async Task GetCalendarAsync_ReturnsIndependentCalendarInstances()
    {
        Calendar calendar = new();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        Calendar first = await _cache.GetCalendarAsync();
        Calendar second = await _cache.GetCalendarAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.Not.SameAs(calendar));
            Assert.That(second, Is.Not.SameAs(calendar));
            Assert.That(second, Is.Not.SameAs(first));
        }
    }

    [Test]
    public async Task GetCalendarAsync_WhenReturnedCalendarIsModified_PreservesCachedCalendar()
    {
        Calendar calendar = new();

        calendar.Events.Add(new CalendarEvent
        {
            Uid = "test-event",
            Summary = "Original title"
        });

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        Calendar first = await _cache.GetCalendarAsync();

        first.Events.Single().Summary = "Modified title";
        first.Events.Clear();

        Calendar second = await _cache.GetCalendarAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second.Events, Has.Count.EqualTo(1));
            Assert.That(second.Events.Single().Summary, Is.EqualTo("Original title"));
            Assert.That(calendar.Events.Single().Summary, Is.EqualTo("Original title"));
        }

        await _calendarLoader.Received(1).GetCalendarAsync(Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task GetCalendarAsync_WhenAttendeeIsModified_PreservesCachedAttendee()
    {
        Calendar calendar = new();
        CalendarEvent calendarEvent = new();

        calendarEvent.Attendees.Add(new Attendee
        {
            CommonName = "Joanna"
        });

        calendar.Events.Add(calendarEvent);

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        Calendar first = await _cache.GetCalendarAsync();

        first.Events.Single().Attendees.Single().CommonName = "Modified";

        Calendar second = await _cache.GetCalendarAsync();

        Assert.That(second.Events.Single().Attendees.Single().CommonName, Is.EqualTo("Joanna"));
    }


    [Test]
    public async Task GetCalendarAsync_WhenRecurrenceRuleIsModified_PreservesCachedRecurrenceRule()
    {
        Calendar calendar = new();
        CalendarEvent calendarEvent = new()
        {
            RecurrenceRule = new RecurrencePattern(FrequencyType.Weekly, 1)
        };

        calendar.Events.Add(calendarEvent);

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        Calendar first = await _cache.GetCalendarAsync();

        first.Events.Single().RecurrenceRule!.Interval = 2;

        Calendar second = await _cache.GetCalendarAsync();

        Assert.That(second.Events.Single().RecurrenceRule!.Interval, Is.EqualTo(1));
    }
}
