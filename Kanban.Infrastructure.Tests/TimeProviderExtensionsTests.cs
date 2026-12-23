namespace Kanban.Infrastructure.Tests;

public class TimeProviderExtensionsTests
{
    public class FixedTimeProvider (DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Theory]
    [InlineData("2026-12-23T23:30:00Z", "2026-12-24")]
    [InlineData("2026-12-23T22:30:00Z", "2026-12-23")]
    [InlineData("2026-07-19T22:30:00Z", "2026-07-20")]
    public void Today_is_the_date_in_the_given_time_zone_not_in_UTC(string utcInstant, string expectedDate)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");
        var timeProvider = new FixedTimeProvider(DateTimeOffset.Parse(utcInstant));

        var today = timeProvider.Today(zone);
        
        Assert.Equal(DateOnly.Parse(expectedDate), today);
    }
}