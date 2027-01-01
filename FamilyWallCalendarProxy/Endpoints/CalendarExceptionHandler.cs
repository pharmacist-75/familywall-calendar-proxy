using Microsoft.AspNetCore.Diagnostics;

namespace FamilyWallCalendarProxy.Endpoints;

public sealed class CalendarExceptionHandler(ILogger<CalendarExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int statusCode, string title) = exception switch
        {
            HttpRequestException => (StatusCodes.Status503ServiceUnavailable, "FamilyWall calendar is unavailable."),
            OperationCanceledException when !httpContext.RequestAborted.IsCancellationRequested => (StatusCodes.Status503ServiceUnavailable, "FamilyWall calendar request timed out."),
            InvalidDataException => (StatusCodes.Status502BadGateway, "FamilyWall returned invalid calendar data."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        logger.LogError("Calendar request failed with {ExceptionType}. Returning HTTP {StatusCode}.", exception.GetType().Name, statusCode);

        await Results.Problem(statusCode: statusCode, title: title).ExecuteAsync(httpContext);

        return true;
    }
}
