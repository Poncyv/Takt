namespace Kanban.Infrastructure;

public static class TimeProviderExtensions
{
    public static DateOnly Today(this TimeProvider timeProvider, TimeZoneInfo zone)
    {
        DateTimeOffset instantUtc = timeProvider.GetUtcNow();
        DateTimeOffset convertedTime = TimeZoneInfo.ConvertTime(instantUtc, zone);

        return DateOnly.FromDateTime(convertedTime.DateTime);
    }
}