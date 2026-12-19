using NodaTime;
using OrchardCore.Jobs.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Jobs;

public class JobScheduleOccurrenceTests
{
    // In 2026, the clocks of New York go forward on March 8 at 02:00 EST (07:00 UTC), and back on November 1 at
    // 02:00 EDT (06:00 UTC).
    private const string NewYork = "America/New_York";

    [Theory]
    [InlineData("0 3 * * *", "UTC", "2026-06-01T00:00:00Z", "2026-06-01T03:00:00Z")]
    [InlineData("0 3 * * *", NewYork, "2026-06-01T00:00:00Z", "2026-06-01T07:00:00Z")]

    // A local time skipped when the clocks go forward occurs once they did, shifted by the length of the gap.
    [InlineData("30 2 * * *", NewYork, "2026-03-08T06:00:00Z", "2026-03-08T07:30:00Z")]
    [InlineData("30 2 * * *", NewYork, "2026-03-08T07:30:00Z", "2026-03-09T06:30:00Z")]

    // An expression that occurs every minute keeps occurring while the clocks repeat the hour.
    [InlineData("* * * * *", NewYork, "2026-11-01T05:59:00Z", "2026-11-01T06:00:00Z")]
    [InlineData("0 * * * *", NewYork, "2026-11-01T05:00:00Z", "2026-11-01T06:00:00Z")]

    // A local time of a daily expression that occurs twice occurs once, the first time.
    [InlineData("30 1 * * *", NewYork, "2026-11-01T05:00:00Z", "2026-11-01T05:30:00Z")]
    [InlineData("30 1 * * *", NewYork, "2026-11-01T05:30:00Z", "2026-11-02T06:30:00Z")]
    [InlineData("30 1 * * *", NewYork, "2026-11-01T06:10:00Z", "2026-11-02T06:30:00Z")]
    public void GetNextOccurrence_AroundClockChanges_ReturnsOccurrenceOfExpression(string cron, string timeZoneId, string afterUtc, string expectedUtc)
    {
        // Arrange
        var zone = DateTimeZoneProviders.Tzdb[timeZoneId];
        var after = DateTime.Parse(afterUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal);

        // Act
        var next = JobScheduleManager.GetNextOccurrence(cron, zone, after);

        // Assert
        Assert.Equal(DateTime.Parse(expectedUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal), next);
    }

    [Fact]
    public void GetNextOccurrence_ExpressionThatNeverOccurs_ReturnsNull()
    {
        // Act
        var next = JobScheduleManager.GetNextOccurrence("0 0 31 2 *", DateTimeZone.Utc, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        // Assert
        Assert.Null(next);
    }
}
