using FamilyWallCalendarProxy.Configuration;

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
    .ValidateOnStart();

WebApplication app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();