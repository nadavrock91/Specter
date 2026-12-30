using System.Globalization;
using System.Text.Json;
using Specter.Models;

namespace Specter.Services;

public sealed class PointsDiscussionService(ClientDatabaseService database, PointsService points,
    string username)
{
    public Task<string> BuildPackageAsync() => BuildPackageAsync(DateTime.Today,
        AppStrings.RewardDiscussionInstruction, AppStrings.RewardAlignmentInstruction,
        option => option.Name,
        option => AppStrings.RewardStatMeaning(option.Code, option.UserLabel),
        definition => definition.Values);

    public async Task<string> BuildPackageAsync(DateTime localToday, string instruction,
        string alignmentInstruction, Func<RewardStatOption, string> statName,
        Func<RewardStatOption, string> statMeaning,
        Func<SetupCommandDefinition, string> commandValues)
    {
        DateTime today = localToday.Date;
        var connection = await database.GetConnectionAsync();
        var rules = await points.GetRulesAsync(database, username);
        var stats = (await points.GetStatOptionsAsync(database, username))
            .Where(x => x.IsSelectable).ToList();
        var gamePoints = await new SalesGameService(database, username).GetPointsAsync();
        var alignment = await new PointsSalesAlignmentService(database, username).GetAsync(today);
        string start = today.AddDays(-29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var events = (await connection.Table<PointEvent>().Where(x => x.Username == username).ToListAsync())
            .Where(x => string.CompareOrdinal(x.LocalDate, start) >= 0).ToList();
        var occurrences = (await connection.Table<StatOccurrence>().Where(x => x.Username == username).ToListAsync())
            .Where(x => string.CompareOrdinal(x.LocalDate, start) >= 0).ToList();
        var numbers = (await connection.Table<ShiftChecklistNumber>()
            .Where(x => x.Username == username).ToListAsync())
            .Where(x => string.CompareOrdinal(x.LocalDate, start) >= 0).ToList();
        var days = Enumerable.Range(0, 30).Select(offset =>
        {
            string date = today.AddDays(offset - 29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var dailyEvents = events.Where(x => x.LocalDate == date).ToList();
            var dailyStats = occurrences.Where(x => x.LocalDate == date).ToList();
            var dailyNumbers = numbers.Where(x => x.LocalDate == date)
                .ToDictionary(x => x.ChecklistItemId, x => x.Value);
            return new
            {
                date,
                points = dailyEvents.Sum(x => x.Points),
                points_by_rule = dailyEvents.GroupBy(x => x.RuleId?.ToString(CultureInfo.InvariantCulture) ?? "unassigned")
                    .ToDictionary(x => x.Key, x => x.Sum(y => y.Points)),
                stat_counts = stats.ToDictionary(x => x.Code,
                    x => RewardStatCodes.TryGetChecklistNumberId(x.Code, out int itemId)
                        ? dailyNumbers.GetValueOrDefault(itemId)
                        : dailyStats.Count(y => y.StatCode == x.Code))
            };
        }).ToArray();
        var commands = SetupCommandsService.RewardRuleActions;
        var package = new
        {
            rules = rules.Select(x => new
            {
                id = x.Id, type = x.RuleType, trigger = x.TriggerCode, checklist = x.ChecklistSection,
                stat = x.StatCode, denominator = x.DenominatorStatCode,
                x.PointsPerUnit, x.Percentage, x.PointsPerPercentagePoint,
                x.MinimumPercentage, x.MaximumPercentage, x.FlatBonus, x.TargetCount,
                x.TargetPercentage, x.GoalPoints, enabled = x.IsEnabled, purpose = x.Purpose
            }),
            stats = stats.Select(x => new { code = x.Code, name = statName(x),
                checklist = x.ChecklistSection, item_text = x.ChecklistSection.Length == 0 ? "" : x.UserLabel,
                meaning = statMeaning(x) }),
            alignment,
            last_30_days = days,
            sales_game_points = gamePoints.Select(x => new { x.Id, x.Text, x.Priority, x.Category }),
            reward_rule_commands = commands.Select(x => new { action = x.Code, required = x.Required,
                optional = x.Optional, allowed_values = commandValues(x) }),
            example = JsonSerializer.Deserialize<JsonElement>("[" + commands.First(x => x.Code == "add_reward_rule").Example + "]")
        };
        return instruction + Environment.NewLine + alignmentInstruction +
            Environment.NewLine + Environment.NewLine +
            JsonSerializer.Serialize(package, new JsonSerializerOptions { WriteIndented = true });
    }
}
