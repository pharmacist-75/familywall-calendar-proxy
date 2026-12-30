namespace FamilyWallCalendarProxy.Services;

public interface IFamilyWallCalendarSource
{
    Task<string> GetCalendarAsync(CancellationToken cancellationToken = default);
}
