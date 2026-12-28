using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class AgingAndOrderTests
{
    private static readonly DateTime Today = new(2025, 6, 20);

    private static DateTime LocalDateTime(int daysAgo, int hour, int minute) =>
        DateTime.SpecifyKind(Today.AddDays(-daysAgo).AddHours(hour).AddMinutes(minute),
            DateTimeKind.Local).ToUniversalTime();

    [Theory]
    [InlineData(0, LeadAgingBucket.Today)]
    [InlineData(1, LeadAgingBucket.OneDay)]
    [InlineData(2, LeadAgingBucket.TwoToThreeDays)]
    [InlineData(3, LeadAgingBucket.TwoToThreeDays)]
    [InlineData(4, LeadAgingBucket.FourToSixDays)]
    [InlineData(6, LeadAgingBucket.FourToSixDays)]
    [InlineData(7, LeadAgingBucket.SevenOrMoreDays)]
    public void HomeAgingUsesCalendarDayBoundaries(int daysAgo, LeadAgingBucket bucket)
    {
        var lead = new Client { LastCalledDate = LocalDateTime(daysAgo, 23, 59) };
        Assert.Equal(daysAgo, ClientDatabaseService.GetLeadAging(lead, Today).DaysSinceCall);
        Assert.Equal(bucket, ClientDatabaseService.GetLeadAging(lead, Today).Bucket);
    }

    [Fact]
    public void OneMinuteEitherSideOfMidnightChangesBucket()
    {
        var yesterday = new Client { LastCalledDate = LocalDateTime(1, 23, 59) };
        var today = new Client { LastCalledDate = LocalDateTime(0, 0, 0) };
        Assert.Equal(LeadAgingBucket.OneDay, ClientDatabaseService.GetLeadAging(yesterday, Today).Bucket);
        Assert.Equal(LeadAgingBucket.Today, ClientDatabaseService.GetLeadAging(today, Today).Bucket);
    }

    [Fact]
    public void MustCallOrderPrioritizesNeverCalledThenLastCallAgeThenFlagAge()
    {
        var leads = new[]
        {
            Lead(1, 3, 10), Lead(2, null, 2), Lead(3, 3, null),
            Lead(4, null, null), Lead(5, 7, 1), Lead(6, 3, 5)
        };
        Assert.Equal(new[] { 4, 2, 5, 3, 1, 6 },
            MustCallLeadOrder.Sort(leads, Today).Select(lead => lead.Id));
        Assert.Null(MustCallLeadOrder.FlaggedDays(leads[2], Today));
    }

    private static Client Lead(int id, int? lastCalledDaysAgo, int? flaggedDaysAgo) => new()
    {
        Id = id,
        IsMustCall = true,
        LastCalledDate = lastCalledDaysAgo.HasValue
            ? LocalDateTime(lastCalledDaysAgo.Value, 12, 0) : null,
        MustCallSetAt = flaggedDaysAgo.HasValue
            ? LocalDateTime(flaggedDaysAgo.Value, 12, 0) : null
    };
}
