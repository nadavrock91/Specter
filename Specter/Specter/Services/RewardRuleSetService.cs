using System.Globalization;
using System.Text.Json;
using Specter.Models;
using SQLite;

namespace Specter.Services;

public static class RuleSetPeriods
{
    public const string Last30Days = "last_30_days";
    public const string Last90Days = "last_90_days";
    public const string AllTime = "all_time";
}

public sealed record RuleSetDay(DateTime Date, int ActualPoints, int? RescoredPoints,
    bool IsWorkingDay, IReadOnlyList<int> PartialRuleIds);

public sealed record RuleSetComparison(RewardRuleSet Set, string Period,
    IReadOnlyList<RuleSetDay> Days, decimal? FirstAverage, decimal? SecondAverage)
{
    public decimal? Change => FirstAverage.HasValue && SecondAverage.HasValue
        ? SecondAverage.Value - FirstAverage.Value : null;
}

public sealed class RewardRuleSetService(ClientDatabaseService database, string username)
{
    private static readonly JsonSerializerOptions JsonOptions = new();

    internal static RewardRuleSet EnsureInitial(SQLiteConnection connection,
        string username, DateTime? localToday = null)
    {
        var existing = connection.Table<RewardRuleSet>()
            .Where(item => item.Username == username).OrderByDescending(item => item.Number)
            .FirstOrDefault();
        if (existing != null) return existing;
        string earliest = connection.Table<PointEvent>()
            .Where(item => item.Username == username).ToList()
            .Select(item => item.LocalDate)
            .Where(item => DateTime.TryParseExact(item, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            .OrderBy(item => item, StringComparer.Ordinal).FirstOrDefault()
            ?? DateCode(localToday ?? DateTime.Today);
        var first = new RewardRuleSet
        {
            Username = username, Number = 1, ActiveFromLocalDate = earliest,
            CreatedAtUtc = DateTime.UtcNow, RulesJson = Snapshot(connection, username)
        };
        connection.Insert(first);
        return first;
    }

    internal static RewardRuleSet CaptureChange(SQLiteConnection connection,
        string username, DateTime? localToday = null)
    {
        var latest = EnsureInitial(connection, username, localToday);
        string snapshot = Snapshot(connection, username);
        if (snapshot == latest.RulesJson) return latest;
        var next = new RewardRuleSet
        {
            Username = username, Number = latest.Number + 1,
            ActiveFromLocalDate = DateCode(localToday ?? DateTime.Today),
            CreatedAtUtc = DateTime.UtcNow, RulesJson = snapshot
        };
        connection.Insert(next);
        return next;
    }

    public async Task<IReadOnlyList<RewardRuleSet>> GetSetsAsync()
    {
        var connection = await database.GetConnectionAsync();
        await connection.RunInTransactionAsync(db => CaptureChange(db, username));
        return (await connection.Table<RewardRuleSet>()
            .Where(item => item.Username == username).ToListAsync())
            .OrderBy(item => item.Number).ToList();
    }

    public async Task<RuleSetComparison> CompareAsync(int setId, string period,
        DateTime? localToday = null)
    {
        DateTime today = (localToday ?? DateTime.Today).Date;
        var connection = await database.GetConnectionAsync();
        var set = await connection.Table<RewardRuleSet>()
            .FirstOrDefaultAsync(item => item.Id == setId && item.Username == username)
            ?? throw new InvalidOperationException(AppStrings.RewardRuleSetMissing);
        var events = await connection.Table<PointEvent>()
            .Where(item => item.Username == username).ToListAsync();
        var occurrences = await connection.Table<StatOccurrence>()
            .Where(item => item.Username == username).ToListAsync();
        var completions = await connection.Table<ShiftChecklistCompletion>()
            .Where(item => item.Username == username).ToListAsync();
        var numbers = await connection.Table<ShiftChecklistNumber>()
            .Where(item => item.Username == username).ToListAsync();
        return Calculate(set, period, today, events, occurrences, completions, numbers);
    }

    public static RuleSetComparison Calculate(RewardRuleSet set, string period,
        DateTime localToday, IReadOnlyList<PointEvent> events,
        IReadOnlyList<StatOccurrence> occurrences,
        IReadOnlyList<ShiftChecklistCompletion> completions,
        IReadOnlyList<ShiftChecklistNumber> numbers)
    {
        DateTime today = localToday.Date;
        DateTime first = period switch
        {
            RuleSetPeriods.Last30Days => today.AddDays(-29),
            RuleSetPeriods.Last90Days => today.AddDays(-89),
            RuleSetPeriods.AllTime => EarliestDate(today, events, occurrences,
                completions, numbers),
            _ => throw new ArgumentOutOfRangeException(nameof(period))
        };
        var rules = set.Rules.Where(rule => rule.IsEnabled && !rule.IsDeleted).ToList();
        var firstSourceDates = occurrences.Where(item => IsDateCode(item.LocalDate))
            .GroupBy(item => item.StatCode)
            .ToDictionary(group => group.Key, group => group.Min(item => item.LocalDate));
        foreach (var number in numbers)
        {
            if (!IsDateCode(number.LocalDate)) continue;
            string code = RewardStatCodes.ForChecklistNumber(number.ChecklistItemId);
            if (!firstSourceDates.TryGetValue(code, out string? known) ||
                string.CompareOrdinal(number.LocalDate, known) < 0)
                firstSourceDates[code] = number.LocalDate;
        }
        var firstCompletionDates = completions.Where(item => IsDateCode(item.LocalDate))
            .GroupBy(item => item.Section)
            .ToDictionary(group => group.Key, group => group.Min(item => item.LocalDate));
        foreach (var (section, date) in firstCompletionDates)
        {
            string code = RewardStatCodes.ForChecklistSection(section);
            if (!firstSourceDates.TryGetValue(code, out string? known) ||
                string.CompareOrdinal(date, known) < 0)
                firstSourceDates[code] = date;
        }
        var eventsByDate = events.GroupBy(item => item.LocalDate)
            .ToDictionary(group => group.Key, group => group.ToList());
        var occurrencesByDate = occurrences.GroupBy(item => item.LocalDate)
            .ToDictionary(group => group.Key, group => group.ToList());
        var completionsByDate = completions.GroupBy(item => item.LocalDate)
            .ToDictionary(group => group.Key, group => group.ToList());
        var numbersByDate = numbers.GroupBy(item => item.LocalDate)
            .ToDictionary(group => group.Key, group => group.ToList());
        var days = new List<RuleSetDay>();
        for (DateTime date = first; date <= today; date = date.AddDays(1))
        {
            string code = DateCode(date);
            var dayEvents = eventsByDate.GetValueOrDefault(code) ?? [];
            var dayOccurrences = occurrencesByDate.GetValueOrDefault(code) ?? [];
            var dayCompletions = completionsByDate.GetValueOrDefault(code) ?? [];
            var dayNumbers = numbersByDate.GetValueOrDefault(code) ?? [];
            var counts = dayOccurrences.GroupBy(item => item.StatCode)
                .ToDictionary(group => group.Key, group => group.Count());
            var values = dayNumbers.ToDictionary(item => item.ChecklistItemId,
                item => item.Value);
            var completed = dayCompletions.Select(item => item.Section).ToHashSet();
            var partial = new List<int>();
            int total = 0;
            foreach (var rule in rules)
            {
                bool unknown = !firstSourceDates.TryGetValue(rule.StatCode, out string? start)
                    || string.CompareOrdinal(code, start) < 0;
                if (rule.RuleType == RewardRuleTypes.Ratio)
                    unknown |= !firstSourceDates.TryGetValue(rule.DenominatorStatCode,
                        out string? denominatorStart) ||
                        string.CompareOrdinal(code, denominatorStart) < 0;
                if (rule.TriggerCode == RewardTriggerCodes.Checklist)
                    unknown |= !firstCompletionDates.TryGetValue(rule.ChecklistSection,
                        out string? completionStart) ||
                        string.CompareOrdinal(code, completionStart) < 0;
                if (unknown) { partial.Add(rule.Id); continue; }
                if (rule.TriggerCode == RewardTriggerCodes.Checklist &&
                    !completed.Contains(rule.ChecklistSection)) continue;
                int units = Count(rule.StatCode, rule.ChecklistSection, counts, values);
                int denominator = rule.RuleType == RewardRuleTypes.Ratio
                    ? Count(rule.DenominatorStatCode, rule.ChecklistSection, counts, values) : 0;
                if (rule.TriggerCode == RewardTriggerCodes.Live &&
                    rule.RuleType == RewardRuleTypes.PerUnit &&
                    !RewardStatCodes.TryGetChecklistNumberId(rule.StatCode, out _))
                    total = checked(total + checked(units * rule.PointsPerUnit));
                else
                    total = checked(total + PointsService.CalculateAward(rule, units, denominator).Points);
            }
            bool working = dayEvents.Count > 0 ||
                dayOccurrences.Any(item => item.StatCode == RewardStatCodes.CallAttempt);
            days.Add(new(date, dayEvents.Sum(item => item.Points),
                partial.Count == 0 ? total : null, working, partial));
        }
        DateTime midpoint = first.AddDays((today - first).Days / 2);
        decimal? Average(IEnumerable<RuleSetDay> source)
        {
            var eligible = source.Where(item => item.IsWorkingDay &&
                item.RescoredPoints.HasValue).ToList();
            return eligible.Count == 0 ? null : Math.Round(
                (decimal)eligible.Sum(item => item.RescoredPoints!.Value) / eligible.Count, 2);
        }
        return new(set, period, days, Average(days.Where(item => item.Date <= midpoint)),
            Average(days.Where(item => item.Date > midpoint)));
    }

    private static int Count(string statCode, string section,
        IReadOnlyDictionary<string, int> counts, IReadOnlyDictionary<int, int> numbers)
    {
        if (RewardStatCodes.TryGetChecklistNumberId(statCode, out int itemId))
            return numbers.GetValueOrDefault(itemId);
        if (statCode == RewardStatCodes.ForChecklistSection(section)) return 1;
        return counts.GetValueOrDefault(statCode);
    }

    private static DateTime EarliestDate(DateTime today,
        IReadOnlyList<PointEvent> events, IReadOnlyList<StatOccurrence> occurrences,
        IReadOnlyList<ShiftChecklistCompletion> completions,
        IReadOnlyList<ShiftChecklistNumber> numbers)
    {
        var dates = events.Select(item => item.LocalDate)
            .Concat(occurrences.Select(item => item.LocalDate))
            .Concat(completions.Select(item => item.LocalDate))
            .Concat(numbers.Select(item => item.LocalDate))
            .Select(item => DateTime.TryParseExact(item, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    ? date : today).Where(item => item <= today).ToList();
        return dates.Count == 0 ? today : dates.Min();
    }

    private static string Snapshot(SQLiteConnection connection, string username) =>
        JsonSerializer.Serialize(connection.Table<RewardRule>()
            .Where(rule => rule.Username == username && !rule.IsDeleted).ToList()
            .OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id), JsonOptions);

    private static string DateCode(DateTime date) => date.Date.ToString("yyyy-MM-dd",
        CultureInfo.InvariantCulture);

    private static bool IsDateCode(string value) => DateTime.TryParseExact(value,
        "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
}
