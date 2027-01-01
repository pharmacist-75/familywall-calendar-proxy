using FamilyWallCalendarProxy.Configuration;
using FamilyWallCalendarProxy.Endpoints;
using FamilyWallCalendarProxy.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<FamilyWallOptions>()
    .BindConfiguration(FamilyWallOptions.SectionName)
    .Validate(
        options => Uri.TryCreate(
            options.CalendarUrl,
            UriKind.Absolute,
            out Uri? uri) && uri.Scheme == Uri.UriSchemeHttps,
        "FamilyWall calendar URL must be a valid HTTPS URL.")
    .Validate(options => options.RefreshIntervalMinutes > 0, "Refresh interval must be greater than zero.")
    .Validate(options => options.RetryIntervalSeconds > 0, "Retry interval must be greater than zero.")
    .ValidateOnStart();

builder.Services
    .AddHttpClient(FamilyWallCalendarSource.HttpClientName, client =>
    {
        client.Timeout = TimeSpan.FromSeconds(30);
    })
    .RemoveAllLoggers();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IFamilyWallCalendarSource, FamilyWallCalendarSource>();
builder.Services.AddSingleton<IFamilyWallCalendarLoader, FamilyWallCalendarLoader>();
builder.Services.AddSingleton<IFamilyWallCalendarService, FamilyWallCalendarCache>();
builder.Services.AddSingleton<ICalendarParticipantResolver, CalendarParticipantResolver>();
builder.Services.AddSingleton<ICalendarFilter, CalendarFilter>();
builder.Services.AddSingleton<ICalendarTitleEnricher, CalendarTitleEnricher>();
builder.Services.AddSingleton<ICalendarSerializer, CalendarSerializer>();

builder.Services.AddExceptionHandler<CalendarExceptionHandler>();
builder.Services.AddProblemDetails();

WebApplication app = builder.Build();

app.UseExceptionHandler();

app.MapCalendarEndpoints();

app.Run();

public partial class Program;