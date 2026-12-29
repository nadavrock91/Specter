using Specter.Models;
using Specter.Services;
using System.Text.Json;

namespace Specter.Tests;

public sealed class PointsSalesAlignmentTests
{
    private static readonly DateTime Today = new(2025, 1, 30);

    [Fact]
    public void PointsPerSaleUsesSaleDateAndHasNoValueWithoutSales()
    {
        var events = new[] { Event(1, 6, Today) };
        var without = PointsSalesAlignmentService.Calculate(Today, events, [], [], []);
        var with = PointsSalesAlignmentService.Calculate(Today, events, [],
            [new Sale { Date = Today, Name = "Sale" }], []);

        Assert.Null(without.Windows[0].PointsPerSale);
        Assert.Equal(0, without.Windows[0].SalesMade);
        Assert.Equal(6m, with.Windows[0].PointsPerSale);
        Assert.Equal(1, with.Windows[0].SalesMade);
    }

    [Fact]
    public void CorrelationHandlesPerfectPositiveNoneAndNegative()
    {
        Assert.Equal(1, PointsSalesAlignmentService.Correlation([1, 2, 3], [1, 2, 3]));
        Assert.Equal(0, PointsSalesAlignmentService.Correlation([1, 2, 3], [1, 0, 1]));
        Assert.Equal(-1, PointsSalesAlignmentService.Correlation([1, 2, 3], [3, 2, 1]));
        Assert.Equal(0, PointsSalesAlignmentService.Correlation([1, 1, 1], [0, 1, 2]));
        Assert.Equal("negative", PointsSalesAlignmentService.CorrelationBand(-0.1));
        Assert.Equal("none", PointsSalesAlignmentService.CorrelationBand(0));
    }

    [Fact]
    public void CorrelationUsesOnlyDaysWithPointEventsOrLoggedCalls()
    {
        var first = new DateTime(2025, 1, 1);
        var second = first.AddDays(1);
        var offDay = first.AddDays(2);
        var snapshot = PointsSalesAlignmentService.Calculate(Today,
            [Event(1, 1, first), Event(1, 2, second)],
            [new StatOccurrence { StatCode = RewardStatCodes.CallAttempt,
                LocalDate = "2025-01-02" }],
            [new Sale { Date = second }, new Sale { Date = offDay }], []);

        var window = snapshot.Windows[0];
        Assert.Equal(2, window.WorkingDays);
        Assert.Equal(2, window.SalesMade);
        Assert.Equal(1, window.Correlation);
    }

    [Fact]
    public void ReviewRequiresTenPointDaysAndWeakOrNegativeCorrelation()
    {
        Assert.Equal(PointsSalesAlignmentStatus.NotEnoughData,
            PointsSalesAlignmentService.RuleStatus(9, -1));
        Assert.Equal(PointsSalesAlignmentStatus.Review,
            PointsSalesAlignmentService.RuleStatus(10, -1));
        Assert.Equal(PointsSalesAlignmentStatus.Review,
            PointsSalesAlignmentService.RuleStatus(10, 0.1));
        Assert.Equal(PointsSalesAlignmentStatus.None,
            PointsSalesAlignmentService.RuleStatus(10, 0.11));
        var rules = new[] { Rule(1), Rule(2), Rule(3) };
        var events = Enumerable.Range(0, 10).SelectMany(day =>
        {
            DateTime date = Today.AddDays(-day);
            var dayEvents = new List<PointEvent> { Event(1, 1, date), Event(3, 10 - day, date) };
            if (day < 9) dayEvents.Add(Event(2, 1, date));
            return dayEvents;
        }).ToList();
        var sales = Enumerable.Range(0, 10).SelectMany(day =>
            Enumerable.Range(0, day + 1).Select(_ => new Sale { Date = Today.AddDays(-day) }))
            .ToList();
        var window = PointsSalesAlignmentService.Calculate(Today, events, [], sales, rules)
            .Windows[0];

        Assert.Equal(PointsSalesAlignmentStatus.Review,
            window.Rules.Single(rule => rule.RuleId == 1).Status);
        Assert.Equal(10, window.Rules.Single(rule => rule.RuleId == 1).PointDays);
        Assert.Equal(PointsSalesAlignmentStatus.NotEnoughData,
            window.Rules.Single(rule => rule.RuleId == 2).Status);
        Assert.Equal(9, window.Rules.Single(rule => rule.RuleId == 2).PointDays);
        Assert.Equal(PointsSalesAlignmentStatus.Review,
            window.Rules.Single(rule => rule.RuleId == 3).Status);
        Assert.Equal(-1, window.Rules.Single(rule => rule.RuleId == 3).Correlation);
    }

    [Fact]
    public async Task DiscussionPackageContainsTheSharedAlignmentFigures()
    {
        await using var test = new TestDatabase();
        var connection = await test.Clients.GetConnectionAsync();
        var rule = new RewardRule { Username = TestDatabase.Username,
            Purpose = "Calls", StatCode = RewardStatCodes.CallAttempt, PointsPerUnit = 2 };
        await connection.InsertAsync(rule);
        await connection.InsertAsync(new PointEvent { Username = TestDatabase.Username,
            RuleId = rule.Id, LocalDate = "2025-01-30", OccurredAt = Today, Points = 2 });
        await connection.InsertAsync(new Sale { Username = TestDatabase.Username,
            Date = Today, Name = "Sale", ClientNumber = "C-1" });

        var expected = await new PointsSalesAlignmentService(test.Clients, TestDatabase.Username)
            .GetAsync(Today);
        string package = await new PointsDiscussionService(test.Clients, test.Points,
            TestDatabase.Username).BuildPackageAsync(Today, "Instruction", "Alignment instruction",
            option => option.Code, option => option.Code, _ => "");
        using var document = JsonDocument.Parse(package[package.IndexOf('{')..]);
        string actualJson = JsonSerializer.Serialize(document.RootElement.GetProperty("alignment"));

        Assert.Equal(JsonSerializer.Serialize(expected), actualJson);
        Assert.Contains("Alignment instruction", package);
    }

    private static PointEvent Event(int ruleId, int points, DateTime date) => new()
    {
        RuleId = ruleId, Points = points, LocalDate = date.ToString("yyyy-MM-dd")
    };

    private static RewardRule Rule(int id) => new() { Id = id, Purpose = "Rule " + id };
}
