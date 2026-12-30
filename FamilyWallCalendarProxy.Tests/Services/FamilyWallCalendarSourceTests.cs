using System.Net;
using FamilyWallCalendarProxy.Configuration;
using FamilyWallCalendarProxy.Services;
using FamilyWallCalendarProxy.Tests.Helpers;
using Microsoft.Extensions.Options;

namespace FamilyWallCalendarProxy.Tests.Services;

[TestFixture]
public sealed class FamilyWallCalendarSourceTests
{
    private const string CalendarUrl = "https://example.com/calendar.ics";

    private const string CalendarContent = "BEGIN:VCALENDAR\r\nVERSION:2.0\r\nEND:VCALENDAR\r\n";

    [Test]
    public async Task GetCalendarAsync_ReturnsCalendarContent()
    {
        using StubHttpMessageHandler handler = new((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(CalendarContent)
            }));

        using HttpClient client = new(handler);

        FamilyWallCalendarSource source = CreateSource(client);

        string result = await source.GetCalendarAsync();

        Assert.That(result, Is.EqualTo(CalendarContent));
    }

    [Test]
    public async Task GetCalendarAsync_UsesConfiguredCalendarUrl()
    {
        Uri? requestedUri = null;

        using StubHttpMessageHandler handler = new((request, _) =>
        {
            requestedUri = request.RequestUri;

            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(CalendarContent)
                });
        });

        using HttpClient client = new(handler);

        FamilyWallCalendarSource source = CreateSource(client);

        await source.GetCalendarAsync();

        Assert.That(requestedUri, Is.EqualTo(new Uri(CalendarUrl)));
    }

    [Test]
    public void GetCalendarAsync_WhenRequestFails_ThrowsException()
    {
        using StubHttpMessageHandler handler = new((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

        using HttpClient client = new(handler);

        FamilyWallCalendarSource source = CreateSource(client);

        Assert.ThrowsAsync<HttpRequestException>(async () => await source.GetCalendarAsync());
    }

    [Test]
    public void GetCalendarAsync_WhenCancelled_ThrowsException()
    {
        using StubHttpMessageHandler handler = new((_, token) => Task.FromCanceled<HttpResponseMessage>(token));

        using HttpClient client = new(handler);
        using CancellationTokenSource cancellation = new();

        FamilyWallCalendarSource source = CreateSource(client);

        cancellation.Cancel();

        Assert.CatchAsync<OperationCanceledException>(async () => await source.GetCalendarAsync(cancellation.Token));
    }

    private static FamilyWallCalendarSource CreateSource(HttpClient client)
    {
        FamilyWallOptions options = new()
        {
            CalendarUrl = CalendarUrl
        };

        return new(client, Options.Create(options));
    }
}
