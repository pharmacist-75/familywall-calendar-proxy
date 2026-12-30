using FamilyWallCalendarProxy.Configuration;
using FamilyWallCalendarProxy.Services;
using Ical.Net;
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

        _cache = new(_calendarLoader, Options.Create(options), _timeProvider);
    }

    [Test]
    public async Task GetCalendarAsync_OnFirstRequest_LoadsCalendar()
    {
        Calendar calendar = new();

        _calendarLoader.GetCalendarAsync(Arg.Any<CancellationToken>()).Returns(calendar);

        Calendar result = await _cache.GetCalendarAsync();

        Assert.That(result, Is.SameAs(calendar));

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

        Assert.That(second, Is.SameAs(first));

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
            Assert.That(first, Is.SameAs(firstCalendar));
            Assert.That(second, Is.SameAs(secondCalendar));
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

        Assert.That(results, Is.All.SameAs(calendar));

        await _calendarLoader.Received(1).GetCalendarAsync(Arg.Any<CancellationToken>());
    }
}
