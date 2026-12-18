using System.Globalization;
using Specter.Models;
using SQLite;

namespace Specter.Services;

public static class PointActionCodes
{
    public const string CallAttempt = "call_attempt";
}

public static class RewardStatCodes
{
    public const string CallAttempt = PointActionCodes.CallAttempt;
    public const string LeadAdded = "lead_added";
    public const string ArchivedSold = "archived_sold";
    public const string ArchivedNotSold = "archived_not_sold";
    public const string ArchivedNotALead = "archived_not_a_lead";
    public const string ArchivedSoldByAnother = "archived_sold_by_another";
    public const string ArchivedAutoNoContact = "archived_auto_no_contact";
    public const string ArchivedUnknown = "archived_unknown";
    public const string ObjectionCall = "objection_call";
    public const string ObjectionLogged = "objection_logged";
    public const string ResponseWorked = "response_worked";
    public const string ResponseDidNotWork = "response_did_not_work";
    public const string ChecklistStartCompleted = "checklist_start_completed";
    public const string ChecklistEndCompleted = "checklist_end_completed";

    public static readonly IReadOnlyList<string> Available =
    [
        CallAttempt, LeadAdded, ArchivedSold, ArchivedNotSold,
        ArchivedNotALead, ArchivedSoldByAnother, ArchivedAutoNoContact, ArchivedUnknown,
        ObjectionCall, ObjectionLogged, ResponseWorked, ResponseDidNotWork,
        ChecklistStartCompleted, ChecklistEndCompleted
    ];

    public static string ForArchiveOutcome(string? outcome) => AppStrings.NormalizeArchiveOutcome(outcome) switch
    {
        ArchiveOutcomeValues.Sold => ArchivedSold,
        ArchiveOutcomeValues.NotSold => ArchivedNotSold,
        ArchiveOutcomeValues.NotALead => ArchivedNotALead,
        ArchiveOutcomeValues.SoldByAnother => ArchivedSoldByAnother,
        ArchiveOutcomeValues.AutoNoContact => ArchivedAutoNoContact,
        _ => ArchivedUnknown
    };

    public static string ForChecklistSection(string section) => section switch
    {
        ShiftChecklistSections.Start => ChecklistStartCompleted,
        ShiftChecklistSections.End => ChecklistEndCompleted,
        _ => ""
    };
}

public static class RewardTriggerCodes
{
    public const string Live = "live";
    public const string Checklist = "checklist";
}

public sealed record RulePointBreakdown(int? RuleId, string StatCode,
    string TriggerCode, int Units, int PointsPerUnit, int Points);

public sealed record ChecklistRulePreview(RewardRule Rule, int Units, int Points);

public sealed record DailyPointTotal(DateTime Date, int Points);

public sealed record MonthlyPointAverage(
    DateTime Month,
    int TotalPoints,
    int ActiveDays,
    double AveragePerActiveDay,
    double AveragePerCalendarDay);

public sealed record PointsDashboard(
    int Today,
    int Yesterday,
    double CurrentMonthAverage,
    IReadOnlyList<DailyPointTotal> LastThirtyDays);

public sealed record ScoringVersionDetails(
    ScoringVersion Version,
    IReadOnlyList<ScoringRule> Rules);

public sealed class PointsService
{
    private const string RevertNotePrefix = "revert:";
    private readonly UploadLockService _uploadLock;
    public PointsService(UploadLockService uploadLock) => _uploadLock = uploadLock;
    public event Action<string>? PointsChanged;

    public async Task<int> RecordActionAsync(
        ClientDatabaseService clientDatabase,
        string username,
        string actionCode,
        int? clientId = null)
    {
        if (_uploadLock.IsLocked)
            throw new InvalidOperationException(AppStrings.SyncLockedAfterUpload);
        var connection = await clientDatabase.GetConnectionAsync();
        if (_uploadLock.IsLocked)
            throw new InvalidOperationException(AppStrings.SyncLockedAfterUpload);
        int awardedPoints = 0;
        await connection.RunInTransactionAsync(database =>
        {
            awardedPoints = RecordAction(
                database,
                username,
                actionCode,
                clientId,
                DateTime.UtcNow);
        });
        NotifyPointsChanged(username);
        return awardedPoints;
    }

    internal int RecordAction(
        SQLiteConnection database,
        string username,
        string actionCode,
        int? clientId,
        DateTime occurredAtUtc)
    {
        if (_uploadLock.IsLocked)
            throw new InvalidOperationException(AppStrings.SyncLockedAfterUpload);
        return RecordStat(database, username, actionCode, clientId, occurredAtUtc);
    }

    internal int RecordStat(SQLiteConnection database, string username,
        string statCode, int? clientId, DateTime occurredAtUtc)
    {
        if (_uploadLock.IsLocked)
            throw new InvalidOperationException(AppStrings.SyncLockedAfterUpload);
        var rules = EnsureRewardRules(database, username);
        DateTime utc = occurredAtUtc.Kind == DateTimeKind.Utc
            ? occurredAtUtc : occurredAtUtc.ToUniversalTime();
        string date = utc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        database.Insert(new StatOccurrence
        {
            Username = username, StatCode = statCode, ClientId = clientId,
            OccurredAt = utc, LocalDate = date
        });
        int total = 0;
        foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
            rule.TriggerCode == RewardTriggerCodes.Live && rule.StatCode == statCode))
        {
            total = checked(total + rule.PointsPerUnit);
            database.Insert(new PointEvent
            {
                Username = username, ActionCode = statCode, StatCode = statCode,
                ClientId = clientId, OccurredAt = utc, LocalDate = date,
                VersionId = 0, RuleId = rule.Id, Units = 1,
                PointsPerUnit = rule.PointsPerUnit, Points = rule.PointsPerUnit,
                TriggerCode = RewardTriggerCodes.Live
            });
        }
        return total;
    }

    internal void NotifyPointsChanged(string username) =>
        MainThread.BeginInvokeOnMainThread(() => PointsChanged?.Invoke(username));

    public void NotifyExternalChanges(string username) => NotifyPointsChanged(username);

    public async Task<int> GetTodayActionCountAsync(
        ClientDatabaseService clientDatabase,
        string username,
        string actionCode,
        DateTime? localToday = null)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        string date = (localToday ?? DateTime.Today).Date
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            username,
            actionCode,
            date);
    }

    public async Task<PointsDashboard> GetDashboardAsync(
        ClientDatabaseService clientDatabase,
        string username,
        DateTime? localToday = null)
    {
        DateTime today = (localToday ?? DateTime.Today).Date;
        var daily = await GetDailyTotalsAsync(
            clientDatabase,
            username,
            today.AddDays(-29),
            today);
        int todayPoints = daily.First(item => item.Date == today).Points;
        int yesterdayPoints = daily.FirstOrDefault(item => item.Date == today.AddDays(-1))?.Points ?? 0;
        var monthDays = await GetDailyTotalsAsync(
            clientDatabase,
            username,
            new DateTime(today.Year, today.Month, 1),
            today);
        double monthAverage = monthDays.Sum(item => item.Points) / (double)today.Day;
        return new PointsDashboard(todayPoints, yesterdayPoints, monthAverage, daily);
    }

    public async Task<IReadOnlyList<DailyPointTotal>> GetDailyTotalsAsync(
        ClientDatabaseService clientDatabase,
        string username,
        DateTime firstDate,
        DateTime lastDate)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        string first = firstDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string last = lastDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var rows = await connection.QueryAsync<DailyTotalRow>(
            "SELECT LocalDate, SUM(Points) AS Points FROM point_events WHERE Username = ? AND LocalDate >= ? AND LocalDate <= ? GROUP BY LocalDate",
            username,
            first,
            last);
        var totals = rows.ToDictionary(row => row.LocalDate, row => row.Points);
        var result = new List<DailyPointTotal>();
        for (DateTime date = firstDate.Date; date <= lastDate.Date; date = date.AddDays(1))
        {
            string code = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            result.Add(new DailyPointTotal(date, totals.GetValueOrDefault(code)));
        }
        return result;
    }

    public async Task<IReadOnlyList<MonthlyPointAverage>> GetMonthlyAveragesAsync(
        ClientDatabaseService clientDatabase,
        string username,
        DateTime? localToday = null)
    {
        DateTime today = (localToday ?? DateTime.Today).Date;
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        var rows = await connection.QueryAsync<DailyTotalRow>(
            "SELECT LocalDate, SUM(Points) AS Points, SUM(CASE WHEN Points <> 0 THEN 1 ELSE 0 END) AS AwardCount FROM point_events WHERE Username = ? GROUP BY LocalDate ORDER BY LocalDate",
            username);
        var dailyTotals = rows
            .Select(row => new
            {
                Date = DateTime.ParseExact(
                    row.LocalDate,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                row.Points,
                row.AwardCount
            })
            .GroupBy(item => new DateTime(item.Date.Year, item.Date.Month, 1))
            .ToDictionary(group => group.Key, group => group.ToList());
        if (dailyTotals.Count == 0)
            return [];

        DateTime firstMonth = dailyTotals.Keys.Min();
        DateTime currentMonth = new(today.Year, today.Month, 1);
        var result = new List<MonthlyPointAverage>();
        for (DateTime month = firstMonth; month <= currentMonth; month = month.AddMonths(1))
        {
            var days = dailyTotals.GetValueOrDefault(month) ?? [];
            int total = days.Sum(item => item.Points);
            int activeDays = days.Count(item => item.AwardCount > 0);
            int calendarDays = month == currentMonth
                ? today.Day
                : DateTime.DaysInMonth(month.Year, month.Month);
            result.Add(new MonthlyPointAverage(
                month,
                total,
                activeDays,
                activeDays == 0 ? 0 : total / (double)activeDays,
                total / (double)calendarDays));
        }
        return result
            .OrderByDescending(item => item.Month)
            .ToList();
    }

    public async Task<IReadOnlyList<DailyPointTotal>> GetLastTwelveMonthlyTotalsAsync(
        ClientDatabaseService clientDatabase,
        string username,
        DateTime? localToday = null)
    {
        DateTime today = (localToday ?? DateTime.Today).Date;
        DateTime currentMonth = new(today.Year, today.Month, 1);
        DateTime firstMonth = currentMonth.AddMonths(-11);
        var averages = await GetMonthlyAveragesAsync(clientDatabase, username, today);
        var totals = averages.ToDictionary(item => item.Month, item => item.TotalPoints);
        return Enumerable.Range(0, 12)
            .Select(offset => firstMonth.AddMonths(offset))
            .Select(month => new DailyPointTotal(month, totals.GetValueOrDefault(month)))
            .ToList();
    }

    public async Task<IReadOnlyList<ScoringVersionDetails>> GetVersionsAsync(
        ClientDatabaseService clientDatabase,
        string username)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        var versions = await connection.Table<ScoringVersion>()
            .Where(version => version.Username == username)
            .OrderByDescending(version => version.CreatedAt)
            .ToListAsync();
        var rules = await connection.Table<ScoringRule>().ToListAsync();
        return versions
            .Select(version => new ScoringVersionDetails(
                version,
                rules.Where(rule => rule.VersionId == version.Id).ToList()))
            .ToList();
    }

    public async Task CreateVersionAsync(
        ClientDatabaseService clientDatabase,
        string username,
        int callAttemptPoints,
        string note)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            var activeVersion = EnsureActiveVersion(database, username);
            var activeRules = database.Table<ScoringRule>()
                .Where(rule => rule.VersionId == activeVersion.Id)
                .ToList();
            database.Execute(
                "UPDATE scoring_versions SET IsActive = 0 WHERE Username = ?",
                username);
            var version = new ScoringVersion
            {
                Username = username,
                CreatedAt = DateTime.UtcNow,
                Note = note,
                IsActive = true
            };
            database.Insert(version);
            bool copiedCallAttempt = false;
            foreach (var rule in activeRules)
            {
                bool isCallAttempt = rule.ActionCode == PointActionCodes.CallAttempt;
                database.Insert(new ScoringRule
                {
                    VersionId = version.Id,
                    ActionCode = rule.ActionCode,
                    Points = isCallAttempt ? callAttemptPoints : rule.Points
                });
                copiedCallAttempt |= isCallAttempt;
            }
            if (!copiedCallAttempt)
            {
                database.Insert(new ScoringRule
                {
                    VersionId = version.Id,
                    ActionCode = PointActionCodes.CallAttempt,
                    Points = callAttemptPoints
                });
            }
        });
        NotifyPointsChanged(username);
    }

    public async Task RevertToVersionAsync(
        ClientDatabaseService clientDatabase,
        string username,
        int versionId)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            var source = database.Table<ScoringVersion>()
                .FirstOrDefault(version => version.Id == versionId && version.Username == username)
                ?? throw new InvalidOperationException("The scoring version no longer exists.");
            var sourceRules = database.Table<ScoringRule>()
                .Where(rule => rule.VersionId == source.Id)
                .ToList();
            database.Execute(
                "UPDATE scoring_versions SET IsActive = 0 WHERE Username = ?",
                username);
            var version = new ScoringVersion
            {
                Username = username,
                CreatedAt = DateTime.UtcNow,
                Note = $"{RevertNotePrefix}{source.Id}",
                IsActive = true
            };
            database.Insert(version);
            foreach (var rule in sourceRules)
            {
                database.Insert(new ScoringRule
                {
                    VersionId = version.Id,
                    ActionCode = rule.ActionCode,
                    Points = rule.Points
                });
            }
        });
        NotifyPointsChanged(username);
    }


    public static bool TryGetRevertedVersionId(string note, out int versionId)
    {
        versionId = 0;
        return note.StartsWith(RevertNotePrefix, StringComparison.Ordinal) &&
            int.TryParse(note[RevertNotePrefix.Length..], out versionId);
    }

    public async Task<IReadOnlyList<RewardRule>> GetRulesAsync(
        ClientDatabaseService clientDatabase, string username)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        return (await connection.Table<RewardRule>()
            .Where(rule => rule.Username == username && !rule.IsDeleted)
            .ToListAsync())
            .OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id).ToList();
    }

    public async Task AddRuleAsync(ClientDatabaseService clientDatabase,
        string username, string statCode, string triggerCode,
        string checklistSection, int pointsPerUnit)
    {
        ValidateRule(statCode, triggerCode, checklistSection);
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            var rules = EnsureRewardRules(database, username);
            database.Insert(new RewardRule
            {
                Username = username, StatCode = statCode, TriggerCode = triggerCode,
                ChecklistSection = triggerCode == RewardTriggerCodes.Checklist ? checklistSection : "",
                PointsPerUnit = pointsPerUnit, IsEnabled = true,
                SortOrder = rules.Count == 0 ? 0 : rules.Max(rule => rule.SortOrder) + 1
            });
        });
        NotifyPointsChanged(username);
    }

    public async Task UpdateRuleAsync(ClientDatabaseService clientDatabase,
        string username, RewardRule updated)
    {
        ValidateRule(updated.StatCode, updated.TriggerCode, updated.ChecklistSection);
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            var existing = database.Table<RewardRule>()
                .FirstOrDefault(rule => rule.Id == updated.Id && rule.Username == username && !rule.IsDeleted)
                ?? throw new InvalidOperationException(AppStrings.RewardRuleMissing);
            existing.StatCode = updated.StatCode;
            existing.TriggerCode = updated.TriggerCode;
            existing.ChecklistSection = updated.TriggerCode == RewardTriggerCodes.Checklist
                ? updated.ChecklistSection : "";
            existing.PointsPerUnit = updated.PointsPerUnit;
            existing.IsEnabled = updated.IsEnabled;
            database.Update(existing);
        });
        NotifyPointsChanged(username);
    }

    public async Task DeleteRuleAsync(ClientDatabaseService clientDatabase,
        string username, int ruleId)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.ExecuteAsync(
            "UPDATE reward_rules SET IsDeleted = 1, IsEnabled = 0 WHERE Id = ? AND Username = ?",
            ruleId, username);
        NotifyPointsChanged(username);
    }

    public async Task MoveRuleAsync(ClientDatabaseService clientDatabase,
        string username, int ruleId, int direction)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            var rules = EnsureRewardRules(database, username)
                .Where(rule => !rule.IsDeleted)
                .OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id).ToList();
            int index = rules.FindIndex(rule => rule.Id == ruleId);
            int target = index + direction;
            if (index < 0 || target < 0 || target >= rules.Count) return;
            (rules[index], rules[target]) = (rules[target], rules[index]);
            for (int order = 0; order < rules.Count; order++)
            {
                rules[order].SortOrder = order;
                database.Update(rules[order]);
            }
        });
        NotifyPointsChanged(username);
    }

    public async Task<IReadOnlyList<RulePointBreakdown>> GetTodayBreakdownAsync(
        ClientDatabaseService clientDatabase, string username)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        string date = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var events = await connection.Table<PointEvent>()
            .Where(item => item.Username == username && item.LocalDate == date)
            .ToListAsync();
        return events.GroupBy(item => new
            { item.RuleId, item.StatCode, item.TriggerCode, item.PointsPerUnit })
            .Select(group => new RulePointBreakdown(group.Key.RuleId,
                group.Key.StatCode, group.Key.TriggerCode,
                group.Sum(item => item.Units), group.Key.PointsPerUnit,
                group.Sum(item => item.Points)))
            .OrderBy(item => item.RuleId).ToList();
    }

    public async Task<IReadOnlyList<ChecklistRulePreview>> GetChecklistPreviewAsync(
        ClientDatabaseService clientDatabase, string username, string section,
        DateTime? localDate = null)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        string date = (localDate ?? DateTime.Today).Date
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        List<ChecklistRulePreview> result = [];
        await connection.RunInTransactionAsync(database =>
        {
            var rules = database.Table<RewardRule>()
                .Where(rule => rule.Username == username && !rule.IsDeleted &&
                    rule.IsEnabled && rule.TriggerCode == RewardTriggerCodes.Checklist &&
                    rule.ChecklistSection == section).ToList();
            result = rules.OrderBy(rule => rule.SortOrder).Select(rule =>
            {
                int units = GetDailyStatCount(database, username, rule.StatCode, date,
                    completingSection: section);
                return new ChecklistRulePreview(rule, units,
                    checked(units * rule.PointsPerUnit));
            }).ToList();
        });
        return result;
    }

    internal void ReconcileChecklistAwards(SQLiteConnection database,
        string username, string section, string date, bool isComplete)
    {
        string completionStat = RewardStatCodes.ForChecklistSection(section);
        if (!isComplete)
        {
            database.Execute("DELETE FROM point_events WHERE Username = ? AND LocalDate = ? AND TriggerCode = ? AND ChecklistSection = ?",
                username, date, RewardTriggerCodes.Checklist, section);
            database.Execute("DELETE FROM point_events WHERE Username = ? AND LocalDate = ? AND TriggerCode = ? AND StatCode = ? AND RuleId IS NOT NULL",
                username, date, RewardTriggerCodes.Live, completionStat);
            database.Execute("DELETE FROM stat_occurrences WHERE Username = ? AND LocalDate = ? AND StatCode = ?",
                username, date, completionStat);
            return;
        }

        if (!string.IsNullOrEmpty(completionStat) && database.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND LocalDate = ? AND StatCode = ?",
            username, date, completionStat) == 0)
            RecordStat(database, username, completionStat, null, DateTime.UtcNow);

        var rules = EnsureRewardRules(database, username)
            .Where(rule => !rule.IsDeleted && rule.IsEnabled &&
                rule.TriggerCode == RewardTriggerCodes.Checklist &&
                rule.ChecklistSection == section).ToList();
        database.Execute("DELETE FROM point_events WHERE Username = ? AND LocalDate = ? AND TriggerCode = ? AND ChecklistSection = ?",
            username, date, RewardTriggerCodes.Checklist, section);
        foreach (var rule in rules)
        {
            int units = GetDailyStatCount(database, username, rule.StatCode, date);
            database.Insert(new PointEvent
            {
                Username = username, ActionCode = rule.StatCode, StatCode = rule.StatCode,
                OccurredAt = DateTime.UtcNow, LocalDate = date, VersionId = 0,
                RuleId = rule.Id, Units = units, PointsPerUnit = rule.PointsPerUnit,
                Points = checked(units * rule.PointsPerUnit),
                TriggerCode = RewardTriggerCodes.Checklist, ChecklistSection = section
            });
        }
    }

    private static void ValidateRule(string statCode, string triggerCode, string section)
    {
        if (!RewardStatCodes.Available.Contains(statCode) ||
            (triggerCode != RewardTriggerCodes.Live && triggerCode != RewardTriggerCodes.Checklist) ||
            (triggerCode == RewardTriggerCodes.Checklist &&
                section is not (ShiftChecklistSections.Start or ShiftChecklistSections.End)))
            throw new InvalidOperationException(AppStrings.RewardRuleInvalid);
    }

    internal static string LocalDateCode(DateTime storedUtc) =>
        (storedUtc.Kind == DateTimeKind.Utc ? storedUtc
            : DateTime.SpecifyKind(storedUtc, DateTimeKind.Utc))
        .ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static int GetDailyStatCount(SQLiteConnection database,
        string username, string statCode, string date, string? completingSection = null)
    {
        if (statCode == RewardStatCodes.ForChecklistSection(completingSection ?? ""))
            return 1;
        return database.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            username, statCode, date);
    }

    private static List<RewardRule> EnsureRewardRules(SQLiteConnection database, string username)
    {
        var version = EnsureActiveVersion(database, username);
        var rules = database.Table<RewardRule>()
            .Where(rule => rule.Username == username).ToList();
        if (rules.Count > 0) return rules;
        int points = database.Table<ScoringRule>()
            .FirstOrDefault(rule => rule.VersionId == version.Id &&
                rule.ActionCode == PointActionCodes.CallAttempt)?.Points ?? 1;
        var defaultRule = new RewardRule
        {
            Username = username, StatCode = RewardStatCodes.CallAttempt,
            TriggerCode = RewardTriggerCodes.Live, PointsPerUnit = points,
            IsEnabled = true, SortOrder = 0
        };
        database.Insert(defaultRule);
        return [defaultRule];
    }

    private async Task EnsureUserVersionAsync(
        ISQLiteAsyncConnection connection,
        string username)
    {
        if (_uploadLock.IsLocked) return;
        await connection.RunInTransactionAsync(database =>
            EnsureRewardRules(database, username));
    }

    private static ScoringVersion EnsureActiveVersion(
        SQLiteConnection database,
        string username)
    {
        var activeVersions = database.Table<ScoringVersion>()
            .Where(version => version.Username == username && version.IsActive)
            .OrderByDescending(version => version.CreatedAt)
            .ThenByDescending(version => version.Id)
            .ToList();
        if (activeVersions.Count > 0)
        {
            var active = activeVersions[0];
            foreach (var duplicate in activeVersions.Skip(1))
            {
                duplicate.IsActive = false;
                database.Update(duplicate);
            }
            return active;
        }

        var candidate = new ScoringVersion
        {
            Username = username,
            CreatedAt = DateTime.UtcNow,
            Note = "",
            IsActive = true
        };
        database.Insert(candidate, "OR IGNORE");
        var version = database.Table<ScoringVersion>()
            .Where(item => item.Username == username && item.IsActive)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Unable to create the active scoring version.");
        database.Insert(new ScoringRule
        {
            VersionId = version.Id,
            ActionCode = PointActionCodes.CallAttempt,
            Points = 1
        }, "OR IGNORE");
        return version;
    }

    private sealed class DailyTotalRow
    {
        public string LocalDate { get; set; } = "";
        public int Points { get; set; }
        public int AwardCount { get; set; }
    }
}
