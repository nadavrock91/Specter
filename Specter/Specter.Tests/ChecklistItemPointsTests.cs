using System.Globalization;
using System.Text.Json;
using Specter.Models;
using Specter.Services;
using Specter.Views;

namespace Specter.Tests;

public sealed class ChecklistItemPointsTests
{
    private static string Code(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static async Task<ShiftChecklistItem> AddItemAsync(TestDatabase test,
        string section = ShiftChecklistSections.Start,
        string type = ShiftChecklistItemTypes.Tick)
    {
        await test.Clients.AddShiftChecklistItemAsync(TestDatabase.Username, section,
            "Review calls", type);
        return Assert.Single(await test.Clients.GetShiftChecklistItemsAsync(TestDatabase.Username));
    }

    [Fact]
    public async Task TickAndUntickKeepOneDailyOccurrenceAndMatchingPoints()
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test);
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 10);
        DateTime day = DateTime.Today;
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, day, true);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, day, true);
        var connection = await test.Clients.GetConnectionAsync();
        string stat = RewardStatCodes.ForChecklistItem(item.Id);
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, stat, Code(day)));
        Assert.Equal(10, await connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(SUM(Points), 0) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, stat, Code(day)));
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, day, false);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, stat, Code(day)));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, stat, Code(day)));
    }

    [Theory]
    [InlineData(ShiftChecklistSections.Start)]
    [InlineData(ShiftChecklistSections.End)]
    public async Task SameItemOnTwoDaysHasOneOccurrenceAndAwardOnEachDay(string section)
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test, section);
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 10);
        var connection = await test.Clients.GetConnectionAsync();
        string code = RewardStatCodes.ForChecklistItem(item.Id);
        foreach (var day in new[] { new DateTime(2025, 5, 1), new DateTime(2025, 5, 2) })
        {
            await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, day, true);
            Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, Code(day)));
            Assert.Equal(10, await connection.ExecuteScalarAsync<int>(
                "SELECT COALESCE(SUM(Points), 0) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, Code(day)));
        }
    }

    [Fact]
    public async Task UntickAndRetickOneDayKeepsOtherDayAndAwardsExactPoints()
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test);
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 7);
        var connection = await test.Clients.GetConnectionAsync();
        string code = RewardStatCodes.ForChecklistItem(item.Id);
        var first = new DateTime(2025, 5, 1);
        var second = first.AddDays(1);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, first, true);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, second, true);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, first, false);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, Code(first)));
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, first, true);
        foreach (var day in new[] { first, second })
        {
            Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, Code(day)));
            Assert.Equal(7, await connection.ExecuteScalarAsync<int>(
                "SELECT COALESCE(SUM(Points), 0) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, Code(day)));
        }
    }

    [Fact]
    public async Task SourceKeyAllowsTwoUsersForTheSameItemAndDate()
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test);
        var connection = await test.Clients.GetConnectionAsync();
        string code = RewardStatCodes.ForChecklistItem(item.Id);
        string day = "2025-05-01";
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username,
            new DateTime(2025, 5, 1), true);
        // Item ownership prevents a second user from ticking this row through the
        // public checklist API; exercise the source key with an imported occurrence.
        await connection.InsertAsync(new StatOccurrence
        {
            Username = "second-user", StatCode = code, LocalDate = day,
            SourceKind = code, SourceId = item.Id
        });
        Assert.Equal(2, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE StatCode = ? AND SourceId = ? AND LocalDate = ?",
            code, item.Id, day));
    }

    [Fact]
    public async Task NumberItemEntryAndClearAcrossDaysKeepOccurrencesAndPointsAligned()
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test, type: ShiftChecklistItemTypes.Number);
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 4);
        var connection = await test.Clients.GetConnectionAsync();
        string code = RewardStatCodes.ForChecklistItem(item.Id);
        var first = new DateTime(2025, 5, 1);
        var second = first.AddDays(1);
        await test.Clients.SetShiftChecklistNumberAsync(item.Id, TestDatabase.Username, first, 3);
        await test.Clients.SetShiftChecklistNumberAsync(item.Id, TestDatabase.Username, second, 2);
        await test.Clients.SetShiftChecklistNumberAsync(item.Id, TestDatabase.Username, first, null);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, Code(first)));
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, Code(second)));
        await test.Clients.SetShiftChecklistNumberAsync(item.Id, TestDatabase.Username, first, 1);
        foreach (var day in new[] { first, second })
            Assert.Equal(4, await connection.ExecuteScalarAsync<int>(
                "SELECT COALESCE(SUM(Points), 0) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, Code(day)));
    }

    [Fact]
    public async Task ItemPointsCreateEnabledRuleAndClearingDisablesIt()
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test, ShiftChecklistSections.End);
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 7);
        var rule = Assert.Single(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, item.Id));
        Assert.True(rule.IsEnabled);
        Assert.Equal(RewardRuleTypes.PerUnit, rule.RuleType);
        Assert.Equal(RewardTriggerCodes.Live, rule.TriggerCode);
        Assert.Equal(7, rule.PointsPerUnit);
        Assert.Equal(item.Text, rule.Purpose);
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, null);
        var disabled = Assert.Single(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, item.Id));
        Assert.Equal(rule.Id, disabled.Id);
        Assert.False(disabled.IsEnabled);
    }

    [Fact]
    public async Task NumberEntryAlsoProducesItemOccurrenceAndPackageUsesNumberValue()
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test, type: ShiftChecklistItemTypes.Number);
        await test.Clients.SetShiftChecklistNumberAsync(item.Id, TestDatabase.Username,
            DateTime.Today, 3);
        var connection = await test.Clients.GetConnectionAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, RewardStatCodes.ForChecklistItem(item.Id), Code(DateTime.Today)));
        string package = await new PointsDiscussionService(test.Clients, test.Points,
            TestDatabase.Username).BuildPackageAsync(DateTime.Today, "Instruction", "Alignment",
                stat => stat.Name, stat => stat.Name, definition => definition.Values);
        using var document = JsonDocument.Parse(package[package.IndexOf('{')..]);
        var stats = document.RootElement.GetProperty("stats").EnumerateArray().ToList();
        Assert.Contains(stats, stat => stat.GetProperty("code").GetString() ==
            RewardStatCodes.ForChecklistItem(item.Id) &&
            stat.GetProperty("checklist").GetString() == ShiftChecklistSections.Start &&
            stat.GetProperty("item_text").GetString() == item.Text);
        var today = document.RootElement.GetProperty("last_30_days")[29]
            .GetProperty("stat_counts");
        Assert.Equal(1, today.GetProperty(RewardStatCodes.ForChecklistItem(item.Id)).GetInt32());
        Assert.Equal(3, today.GetProperty(RewardStatCodes.ForChecklistNumber(item.Id)).GetInt32());
        await test.Clients.SetShiftChecklistNumberAsync(item.Id, TestDatabase.Username,
            DateTime.Today, null);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, RewardStatCodes.ForChecklistItem(item.Id), Code(DateTime.Today)));
    }

    [Fact]
    public async Task CommandsAcceptItemStatAndDeletionDisablesRule()
    {
        await using var test = new TestDatabase();
        var item = await AddItemAsync(test);
        var commands = new SetupCommandsService(test.Clients, test.Points, TestDatabase.Username);
        string text = "[{\"action\":\"add_reward_rule\",\"type\":\"per_unit\",\"trigger\":\"live\",\"stat\":\"" +
            RewardStatCodes.ForChecklistItem(item.Id) + "\",\"points_per_unit\":5}]";
        var preview = await commands.PreviewAsync(text);
        Assert.True(preview.IsValid, string.Join("; ", preview.Errors));
        await commands.ApplyAsync(preview, text);
        var added = Assert.Single(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, item.Id));
        Assert.True(added.IsEnabled);
        string editText = "[{\"action\":\"edit_reward_rule\",\"rule\":" + added.Id +
            ",\"stat\":\"" + RewardStatCodes.ForChecklistItem(item.Id) +
            "\",\"points_per_unit\":6}]";
        var editPreview = await commands.PreviewAsync(editText);
        Assert.True(editPreview.IsValid, string.Join("; ", editPreview.Errors));
        await commands.ApplyAsync(editPreview, editText);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id,
            TestDatabase.Username, DateTime.Today, true);
        var connection = await test.Clients.GetConnectionAsync();
        int oldEventCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM point_events WHERE Username = ? AND StatCode = ?",
            TestDatabase.Username, RewardStatCodes.ForChecklistItem(item.Id));
        Assert.True(oldEventCount > 0);
        await test.Clients.DeleteShiftChecklistItemAsync(item.Id, TestDatabase.Username);
        Assert.False(Assert.Single(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, item.Id)).IsEnabled);
        Assert.Equal(oldEventCount, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM point_events WHERE Username = ? AND StatCode = ?",
            TestDatabase.Username, RewardStatCodes.ForChecklistItem(item.Id)));
    }

    [Fact]
    public async Task PastDayCanBeRescoredFromItemOccurrence()
    {
        await using var test = new TestDatabase();
        var defaultRule = Assert.Single(await test.Points.GetRulesAsync(
            test.Clients, TestDatabase.Username));
        defaultRule.IsEnabled = false;
        await test.Points.UpdateRuleAsync(test.Clients, TestDatabase.Username, defaultRule);
        var item = await AddItemAsync(test);
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 8);
        DateTime pastDay = DateTime.Today.AddDays(-1);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username,
            pastDay, true);
        var sets = await new RewardRuleSetService(test.Clients, TestDatabase.Username).GetSetsAsync();
        var comparison = await new RewardRuleSetService(test.Clients, TestDatabase.Username)
            .CompareAsync(sets.Last().Id, RuleSetPeriods.Last30Days, DateTime.Today);
        var day = Assert.Single(comparison.Days.Where(value => value.Date == pastDay));
        Assert.Equal(8, day.RescoredPoints);
        Assert.Equal(8, day.ActualPoints);
    }

    [Theory]
    [InlineData(ShiftChecklistSections.Start, ShiftChecklistItemTypes.Tick)]
    [InlineData(ShiftChecklistSections.End, ShiftChecklistItemTypes.Number)]
    public async Task CreatingWithPointsUsesTheExistingEnabledItemRulePath(
        string section, string itemType)
    {
        await using var test = new TestDatabase();
        var creation = new ChecklistItemCreationService(test.Clients, test.Points);
        Assert.True(await creation.OffersPointsAsync(TestDatabase.Username));
        int id = await creation.CreateAsync(TestDatabase.Username, section,
            "Review calls", itemType, 9, false);
        var rule = Assert.Single(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, id));
        Assert.True(rule.IsEnabled);
        Assert.Equal(RewardRuleTypes.PerUnit, rule.RuleType);
        Assert.Equal(RewardTriggerCodes.Live, rule.TriggerCode);
        Assert.Equal(9, rule.PointsPerUnit);
    }

    [Fact]
    public async Task CreatingWithoutPointsCreatesNoItemRule()
    {
        await using var test = new TestDatabase();
        var creation = new ChecklistItemCreationService(test.Clients, test.Points);
        int id = await creation.CreateAsync(TestDatabase.Username,
            ShiftChecklistSections.Start, "Review calls", ShiftChecklistItemTypes.Tick,
            null, false);
        Assert.Empty(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, id));
    }

    [Fact]
    public async Task OptOutHidesPointsAndIgnoresPointsOnLaterCreations()
    {
        await using var test = new TestDatabase();
        var creation = new ChecklistItemCreationService(test.Clients, test.Points);
        int first = await creation.CreateAsync(TestDatabase.Username,
            ShiftChecklistSections.Start, "First", ShiftChecklistItemTypes.Tick, 5, true);
        Assert.Single(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, first));
        Assert.False(await creation.OffersPointsAsync(TestDatabase.Username));
        int second = await creation.CreateAsync(TestDatabase.Username,
            ShiftChecklistSections.End, "Second", ShiftChecklistItemTypes.Tick, 9, false);
        Assert.Empty(await test.Points.GetRulesUsingChecklistItemAsync(
            test.Clients, TestDatabase.Username, second));
    }

    [Fact]
    public async Task CommandTurnsChecklistPointsPromptOffAndBackOn()
    {
        await using var test = new TestDatabase();
        var creation = new ChecklistItemCreationService(test.Clients, test.Points);
        var commands = new SetupCommandsService(test.Clients, test.Points,
            TestDatabase.Username);
        foreach (bool enabled in new[] { false, true })
        {
            string text = "[{\"action\":\"set_checklist_points_prompt\",\"enabled\":" +
                enabled.ToString().ToLowerInvariant() + "}]";
            var preview = await commands.PreviewAsync(text);
            Assert.True(preview.IsValid, string.Join("; ", preview.Errors));
            await commands.ApplyAsync(preview, text);
            Assert.Equal(enabled, await creation.OffersPointsAsync(TestDatabase.Username));
            string reference = await commands.BuildReferenceAsync();
            Assert.Contains("ask_points_when_creating_checklist_items: " +
                enabled.ToString().ToLowerInvariant(), reference);
        }
    }

    [Fact]
    public void CreateFieldFollowsOptOutButEditingAlwaysShowsIt()
    {
        Assert.Equal(-1, ChecklistItemEditorPage.InitialTypeIndex(true,
            ShiftChecklistItemTypes.Tick));
        Assert.Equal(1, ChecklistItemEditorPage.InitialTypeIndex(false,
            ShiftChecklistItemTypes.Number));
        Assert.True(ChecklistItemEditorPage.ShowsPointsField(true, true, 0));
        Assert.False(ChecklistItemEditorPage.ShowsPointsField(true, false, 0));
        Assert.True(ChecklistItemEditorPage.ShowsPointsField(false, false, 0));
        Assert.False(ChecklistItemEditorPage.ShowsPointsField(false, true, 2));
    }

    [Fact]
    public async Task SettingsSwitchAndCreationReadTheSamePerUserValue()
    {
        await using var test = new TestDatabase();
        await test.InitializeLeadSettingsAsync(false);
        var creation = new ChecklistItemCreationService(test.Clients, test.Points);
        Assert.True(await creation.OffersPointsAsync(TestDatabase.Username));
        await LeadSetupSettingsService.SaveFieldAsync(
            nameof(LeadSetupSettings.AskPointsWhenCreatingChecklistItems), false);
        Assert.False(await creation.OffersPointsAsync(TestDatabase.Username));
        await LeadSetupSettingsService.SaveFieldAsync(
            nameof(LeadSetupSettings.AskPointsWhenCreatingChecklistItems), true);
        Assert.True(await creation.OffersPointsAsync(TestDatabase.Username));
    }
}
