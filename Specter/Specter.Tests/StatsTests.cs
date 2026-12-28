using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class StatsTests
{
    [Fact]
    public void AccuracyUsesFiftyPercentAndExcludesUndecidedOutcomes()
    {
        Client[] archived =
        [
            Lead(50, ArchiveOutcomeValues.Sold),
            Lead(50, ArchiveOutcomeValues.NotSold),
            Lead(49, ArchiveOutcomeValues.NotALead),
            Lead(49, ArchiveOutcomeValues.Sold),
            Lead(75, ArchiveOutcomeValues.SoldByAnother),
            Lead(99, ArchiveOutcomeValues.AutoNoContact),
            Lead(1, ArchiveOutcomeValues.Unknown)
        ];
        var stats = ArchivePredictionStats.Summarize(archived);
        Assert.Equal(5, stats.Decided);
        Assert.Equal(2, stats.Sold);
        Assert.Equal((1, 2, 1, 1), (stats.TruePositives, stats.FalsePositives,
            stats.TrueNegatives, stats.FalseNegatives));
        Assert.Equal(2, stats.Correct);
    }

    [Fact]
    public void CallsClosingRateIsSoldOverSoldPlusNotSold()
    {
        var category = new CallCategorySummary(1, "Retail", 20, 2, 3);
        Assert.Equal(40d, category.ClosingPercentage);
        Assert.Null(new CallCategorySummary(1, "Retail", 20, 0, 0).ClosingPercentage);
    }

    private static Client Lead(int chance, string outcome) => new()
    {
        ClosingChance = chance, ArchiveOutcome = outcome, IsArchived = true
    };
}
