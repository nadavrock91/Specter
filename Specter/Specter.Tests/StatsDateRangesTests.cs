using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class StatsDateRangesTests
{
    [Fact]
    public void CustomRangeIncludesBothDatesAndTheirMidnightEdges()
    {
        var selection = StatsDateRanges.Select(StatsRangePreset.Custom,
            new DateTime(2025, 6, 20), new DateTime(2025, 6, 10), new DateTime(2025, 6, 12));
        Client Lead(DateTime date) => new() { IsArchived = true, ArchivedAt = date };
        Assert.False(selection.Current.Contains(Lead(new DateTime(2025, 6, 9, 23, 59, 59))));
        Assert.True(selection.Current.Contains(Lead(new DateTime(2025, 6, 10, 0, 0, 0))));
        Assert.True(selection.Current.Contains(Lead(new DateTime(2025, 6, 12, 23, 59, 59))));
        Assert.False(selection.Current.Contains(Lead(new DateTime(2025, 6, 13, 0, 0, 0))));
        Assert.False(selection.Current.Contains(new Client { IsArchived = true }));
        Assert.Equal((new DateTime(2025, 6, 7), new DateTime(2025, 6, 9)),
            (selection.Previous!.Start, selection.Previous.End));
    }

    [Theory]
    [InlineData(StatsRangePreset.LastMonth, 2025, 6, 20, 2025, 5, 1, 2025, 5, 31, 2025, 3, 31, 2025, 4, 30)]
    [InlineData(StatsRangePreset.Last30Days, 2025, 6, 20, 2025, 5, 22, 2025, 6, 20, 2025, 4, 22, 2025, 5, 21)]
    [InlineData(StatsRangePreset.Last90Days, 2025, 6, 20, 2025, 3, 23, 2025, 6, 20, 2024, 12, 23, 2025, 3, 22)]
    [InlineData(StatsRangePreset.ThisYear, 2025, 6, 20, 2025, 1, 1, 2025, 6, 20, 2024, 7, 14, 2024, 12, 31)]
    public void PresetUsesSameLengthImmediatelyBefore(StatsRangePreset preset,
        int year, int month, int day, int startYear, int startMonth, int startDay,
        int endYear, int endMonth, int endDay, int previousStartYear,
        int previousStartMonth, int previousStartDay, int previousEndYear,
        int previousEndMonth, int previousEndDay)
    {
        var selection = StatsDateRanges.Select(preset, new DateTime(year, month, day));
        Assert.Equal(new DateTime(startYear, startMonth, startDay), selection.Current.Start);
        Assert.Equal(new DateTime(endYear, endMonth, endDay), selection.Current.End);
        Assert.Equal(new DateTime(previousStartYear, previousStartMonth, previousStartDay),
            selection.Previous!.Start);
        Assert.Equal(new DateTime(previousEndYear, previousEndMonth, previousEndDay),
            selection.Previous.End);
    }

    [Theory]
    [InlineData(2025, 3, 31, 2025, 2, 28)]
    [InlineData(2025, 2, 28, 2025, 1, 28)]
    [InlineData(2024, 3, 31, 2024, 2, 29)]
    public void ThisMonthComparesPreviousMonthThroughClampedDay(int year, int month, int day,
        int previousYear, int previousMonth, int previousDay)
    {
        var selection = StatsDateRanges.Select(StatsRangePreset.ThisMonth,
            new DateTime(year, month, day));
        Assert.Equal(new DateTime(year, month, 1), selection.Current.Start);
        Assert.Equal(new DateTime(year, month, day), selection.Current.End);
        Assert.Equal(new DateTime(previousYear, previousMonth, 1), selection.Previous!.Start);
        Assert.Equal(new DateTime(previousYear, previousMonth, previousDay), selection.Previous.End);
    }

    [Fact]
    public void AllTimePreservesDateLessLegacyArchivedLeadsWithoutComparison()
    {
        var selection = StatsDateRanges.Select(StatsRangePreset.AllTime,
            new DateTime(2025, 6, 20));
        Assert.Null(selection.Previous);
        Assert.True(selection.Current.Contains(new Client { IsArchived = true }));
    }

    [Fact]
    public void EmptyCurrentOrPreviousPeriodHasNoComparisonRate()
    {
        var selection = StatsDateRanges.Select(StatsRangePreset.Last30Days,
            new DateTime(2025, 6, 20));
        Client oldSale = new() { IsArchived = true, ArchivedAt = new DateTime(2025, 4, 1),
            ArchiveOutcome = ArchiveOutcomeValues.Sold };
        Client currentSale = new() { IsArchived = true, ArchivedAt = new DateTime(2025, 6, 10),
            ArchiveOutcome = ArchiveOutcomeValues.Sold };
        var current = ArchivePredictionStats.Summarize(selection.Current.Filter([oldSale, currentSale]));
        var previous = ArchivePredictionStats.Summarize(selection.Previous!.Filter([oldSale, currentSale]));
        Assert.Equal(1, current.Decided);
        Assert.Equal(0, previous.Decided);
        Assert.Null(previous.CloseRate);
        Assert.Null(previous.AccuracyRate);
        Assert.False(ArchivePredictionStats.CanCompare(current, previous));
        Assert.False(ArchivePredictionStats.CanCompare(previous, current));
    }

    [Fact]
    public void MonthlyConductsCountLinkedSalesByConductIdOnlyForSelectedLeads()
    {
        Client included = new() { Id = 1, ArchivedAt = new DateTime(2025, 6, 12) };
        Client excluded = new() { Id = 2, ArchivedAt = new DateTime(2025, 5, 12) };
        var selected = StatsDateRanges.Select(StatsRangePreset.Custom,
            new DateTime(2025, 6, 20), new DateTime(2025, 6, 1), new DateTime(2025, 6, 30))
            .Current.Filter([included, excluded]);
        SaleRecord[] sales =
        [
            new(new Sale { ArchivedClientId = 1, Date = new DateTime(2025, 6, 12) }, [], [10, 11]),
            new(new Sale { ArchivedClientId = 2, Date = new DateTime(2025, 6, 12) }, [], [10]),
            new(new Sale { ArchivedClientId = 1, Date = new DateTime(2025, 5, 12) }, [], [10])
        ];
        var counts = StatsDateRanges.ConductCountsForMonth(new DateTime(2025, 6, 1),
            selected, sales);
        Assert.Equal(2, counts.Count);
        Assert.Equal(1, counts[10]);
        Assert.Equal(1, counts[11]);
    }
}
