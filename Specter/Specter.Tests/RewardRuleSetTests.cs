using System.Text.Json;
using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class RewardRuleSetTests
{
    private static readonly DateTime Today = new(2025, 6, 30);

    [Fact]
    public async Task ChangingRuleCreatesNumberedSnapshotWithoutChangingOldOne()
    {
        await using var test = new TestDatabase();
        var rule = Assert.Single(await test.Points.GetRulesAsync(test.Clients,
            TestDatabase.Username));
        var sets = new RewardRuleSetService(test.Clients, TestDatabase.Username);
        var first = Assert.Single(await sets.GetSetsAsync());
        Assert.Equal(1, first.Number);

        rule.PointsPerUnit = 7;
        await test.Points.UpdateRuleAsync(test.Clients, TestDatabase.Username, rule);
        var all = await sets.GetSetsAsync();
        Assert.Equal([1, 2], all.Select(item => item.Number));
        Assert.Equal(1, Assert.Single(all[0].Rules).PointsPerUnit);
        Assert.Equal(7, Assert.Single(all[1].Rules).PointsPerUnit);
    }

    [Fact]
    public async Task AddMoveAndDeleteEachCreateASet()
    {
        await using var test = new TestDatabase();
        await test.Points.GetRulesAsync(test.Clients, TestDatabase.Username);
        var service = new RewardRuleSetService(test.Clients, TestDatabase.Username);
        var added = new RewardRule { StatCode = RewardStatCodes.CallAttempt,
            PointsPerUnit = 2, Purpose = "Extra calls" };
        await test.Points.AddRuleAsync(test.Clients, TestDatabase.Username, added);
        await test.Points.MoveRuleAsync(test.Clients, TestDatabase.Username, added.Id, -1);
        await test.Points.DeleteRuleAsync(test.Clients, TestDatabase.Username, added.Id);

        var sets = await service.GetSetsAsync();
        Assert.Equal([1, 2, 3, 4], sets.Select(item => item.Number));
        Assert.Equal(2, sets[1].Rules.Count);
        Assert.Equal(added.Id, sets[2].Rules[0].Id);
        Assert.Single(sets[3].Rules);
    }

    [Fact]
    public async Task CommandsApplyCreatesOneNewSetForRuleEdits()
    {
        await using var test = new TestDatabase();
        var rule = Assert.Single(await test.Points.GetRulesAsync(test.Clients,
            TestDatabase.Username));
        var commands = new SetupCommandsService(test.Clients, test.Points,
            TestDatabase.Username);
        string text = $"[{{\"action\":\"edit_reward_rule\",\"rule\":{rule.Id},\"points_per_unit\":4}}]";
        var preview = await commands.PreviewAsync(text);
        Assert.True(preview.IsValid, string.Join("; ", preview.Errors));
        await commands.ApplyAsync(preview, text);

        var sets = await new RewardRuleSetService(test.Clients,
            TestDatabase.Username).GetSetsAsync();
        Assert.Equal([1, 2], sets.Select(item => item.Number));
        Assert.Equal(4, Assert.Single(sets[1].Rules).PointsPerUnit);
        Assert.Contains("Current rule set: 2", await commands.BuildReferenceAsync());
    }

    [Fact]
    public async Task ReScoringPastDayMatchesOldWeightsAndShowsLaterWeightsWithoutWritingEvents()
    {
        await using var test = new TestDatabase();
        var connection = await test.Clients.GetConnectionAsync();
        var date = Today.AddDays(-3);
        var rule = new RewardRule { Username = TestDatabase.Username,
            StatCode = RewardStatCodes.CallAttempt, PointsPerUnit = 2 };
        await connection.InsertAsync(rule);
        for (int index = 0; index < 2; index++)
        {
            await connection.InsertAsync(new StatOccurrence { Username = TestDatabase.Username,
                StatCode = RewardStatCodes.CallAttempt, LocalDate = DateCode(date) });
            await connection.InsertAsync(new PointEvent { Username = TestDatabase.Username,
                RuleId = rule.Id, StatCode = RewardStatCodes.CallAttempt,
                LocalDate = DateCode(date), Points = 2 });
        }
        var service = new RewardRuleSetService(test.Clients, TestDatabase.Username);
        var first = Assert.Single(await service.GetSetsAsync());
        Assert.Equal(DateCode(date), first.ActiveFromLocalDate);

        rule.PointsPerUnit = 5;
        await test.Points.UpdateRuleAsync(test.Clients, TestDatabase.Username, rule);
        var second = (await service.GetSetsAsync()).Last();
        var before = await connection.Table<PointEvent>().ToListAsync();
        var oldComparison = await service.CompareAsync(first.Id,
            RuleSetPeriods.Last30Days, Today);
        var newComparison = await service.CompareAsync(second.Id,
            RuleSetPeriods.Last30Days, Today);

        Assert.Equal(4, oldComparison.Days.Single(item => item.Date == date).ActualPoints);
        Assert.Equal(4, oldComparison.Days.Single(item => item.Date == date).RescoredPoints);
        Assert.Equal(10, newComparison.Days.Single(item => item.Date == date).RescoredPoints);
        Assert.Equal(before.Select(item => item.Id),
            (await connection.Table<PointEvent>().ToListAsync()).Select(item => item.Id));
        Assert.Equal(before.Sum(item => item.Points),
            (await connection.Table<PointEvent>().ToListAsync()).Sum(item => item.Points));
    }

    [Fact]
    public void PartialDaysAreExcludedFromWorkingDayAverages()
    {
        var rule = new RewardRule { Id = 1, StatCode = RewardStatCodes.SaleMade,
            PointsPerUnit = 3 };
        var set = new RewardRuleSet { Number = 1,
            RulesJson = JsonSerializer.Serialize(new[] { rule }) };
        DateTime early = Today.AddDays(-20), late = Today.AddDays(-2);
        var comparison = RewardRuleSetService.Calculate(set, RuleSetPeriods.Last30Days,
            Today,
            [new PointEvent { LocalDate = DateCode(early), Points = 1 },
                new PointEvent { LocalDate = DateCode(late), Points = 3 }],
            [new StatOccurrence { LocalDate = DateCode(early),
                StatCode = RewardStatCodes.CallAttempt },
                new StatOccurrence { LocalDate = DateCode(late),
                    StatCode = RewardStatCodes.SaleMade }], [], []);

        Assert.Contains(1, comparison.Days.Single(item => item.Date == early).PartialRuleIds);
        Assert.Null(comparison.FirstAverage);
        Assert.Equal(3m, comparison.SecondAverage);
    }

    [Fact]
    public void ReScoringUsesAllFourRuleTypesAndChecklistNumberAndCompletionInputs()
    {
        var rules = new[]
        {
            new RewardRule { Id = 1, StatCode = RewardStatCodes.CallAttempt, PointsPerUnit = 2 },
            new RewardRule { Id = 2, StatCode = RewardStatCodes.CallAttempt,
                RuleType = RewardRuleTypes.PercentOfStat, Percentage = "50" },
            new RewardRule { Id = 3, StatCode = RewardStatCodes.SaleMade,
                DenominatorStatCode = RewardStatCodes.CallAttempt, RuleType = RewardRuleTypes.Ratio,
                PointsPerPercentagePoint = "1" },
            new RewardRule { Id = 4, StatCode = RewardStatCodes.CallAttempt,
                RuleType = RewardRuleTypes.DailyGoal, TargetCount = 2,
                TargetPercentage = "100", GoalPoints = 5 },
            new RewardRule { Id = 5, StatCode = RewardStatCodes.CallAttempt,
                TriggerCode = RewardTriggerCodes.Checklist,
                ChecklistSection = ShiftChecklistSections.Start, PointsPerUnit = 3 },
            new RewardRule { Id = 6, StatCode = RewardStatCodes.ForChecklistNumber(12),
                PointsPerUnit = 2 }
        };
        var set = new RewardRuleSet { RulesJson = JsonSerializer.Serialize(rules) };
        var occurrences = new[]
        {
            new StatOccurrence { LocalDate = DateCode(Today), StatCode = RewardStatCodes.CallAttempt },
            new StatOccurrence { LocalDate = DateCode(Today), StatCode = RewardStatCodes.CallAttempt },
            new StatOccurrence { LocalDate = DateCode(Today), StatCode = RewardStatCodes.SaleMade }
        };
        var comparison = RewardRuleSetService.Calculate(set, RuleSetPeriods.Last30Days,
            Today, [], occurrences,
            [new ShiftChecklistCompletion { LocalDate = DateCode(Today),
                Section = ShiftChecklistSections.Start }],
            [new ShiftChecklistNumber { LocalDate = DateCode(Today),
                ChecklistItemId = 12, Value = 4 }]);

        Assert.Equal(74, comparison.Days.Last().RescoredPoints);
        Assert.Empty(comparison.Days.Last().PartialRuleIds);
    }

    private static string DateCode(DateTime date) => date.ToString("yyyy-MM-dd");
}
