namespace FamilyWallCalendarProxy.Configuration;

public sealed class FamilyWallOptions
{
    public const string SectionName = "FamilyWall";

    public string CalendarUrl { get; set; } = string.Empty;

    public int RefreshIntervalMinutes { get; set; } = 15;

    public int RetryIntervalSeconds { get; set; } = 60;
}
