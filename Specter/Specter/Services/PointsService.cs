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
    public const string ChecklistItemPrefix = "checklist_item:";
    public const string ChecklistNumberPrefix = "checklist_number:";
    public const string SaleTypePrefix = "sale_type:";
    public const string SaleConnectedTypePrefix = "sale_connected_type:";
    public const string SaleMade = "sale_made";
    public const string SaleConnected = "sale_connected";
    public static string ForSaleType(int typeId) => SaleTypePrefix + typeId.ToString(CultureInfo.InvariantCulture);
    public static string ForConnectedSaleType(int typeId) => SaleConnectedTypePrefix + typeId.ToString(CultureInfo.InvariantCulture);
    public static bool TryGetSaleTypeId(string code, out int typeId)
    {
        string prefix = code.StartsWith(SaleConnectedTypePrefix, StringComparison.Ordinal)
            ? SaleConnectedTypePrefix : SaleTypePrefix;
        typeId = 0;
        return code.StartsWith(prefix, StringComparison.Ordinal) &&
            int.TryParse(code[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out typeId) && typeId > 0;
    }
    public static string ForChecklistNumber(int itemId) => ChecklistNumberPrefix +
        itemId.ToString(CultureInfo.InvariantCulture);
    public static string ForChecklistItem(int itemId) => ChecklistItemPrefix +
        itemId.ToString(CultureInfo.InvariantCulture);
    public static bool TryGetChecklistItemId(string code, out int itemId)
    {
        itemId = 0;
        return code.StartsWith(ChecklistItemPrefix, StringComparison.Ordinal) &&
            int.TryParse(code[ChecklistItemPrefix.Length..], NumberStyles.None,
                CultureInfo.InvariantCulture, out itemId) && itemId > 0;
    }
    public static bool TryGetChecklistNumberId(string code, out int itemId)
    {
        itemId = 0;
        return code.StartsWith(ChecklistNumberPrefix, StringComparison.Ordinal) &&
            int.TryParse(code[ChecklistNumberPrefix.Length..], NumberStyles.None,
                CultureInfo.InvariantCulture, out itemId) && itemId > 0;
    }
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
        ChecklistStartCompleted, ChecklistEndCompleted, SaleMade, SaleConnected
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

public static class RewardRuleTypes
{
    public const string PerUnit = "per_unit";
    public const string PercentOfStat = "percent_of_stat";
    public const string Ratio = "ratio";
    public const string DailyGoal = "daily_goal";
}

public sealed record RulePointBreakdown(int? RuleId, string StatCode,
    string TriggerCode, int Units, int PointsPerUnit, int Points,
    string RuleType, string DenominatorStatCode, int DenominatorCount,
    string RatioPercent, int TargetCount, string Percentage,
    string PointsPerPercentagePoint, string TargetPercentage,
    string MaximumPercentage);

public sealed record ChecklistRulePreview(RewardRule Rule, int Units, int Points,
    int DenominatorCount = 0, string RatioPercent = "");

public sealed record TodayRuleProgress(RewardRule Rule, int Units,
    int DenominatorCount, string RatioPercent, string GoalProgressPercent,
    int CalculatedPoints, int AwardedPoints);

public sealed record RewardStatOption(string Code, string UserLabel, bool IsSelectable,
    string ChecklistSection = "")
{
    public string Name => RewardStatCodes.TryGetChecklistItemId(Code, out _)
        ? AppStrings.ChecklistItemStatName(UserLabel, ChecklistSection)
        : RewardStatCodes.TryGetChecklistNumberId(Code, out _)
        ? UserLabel
        : RewardStatCodes.TryGetSaleTypeId(Code, out _)
            ? AppStrings.RewardSaleTypeStatName(UserLabel,
                Code.StartsWith(RewardStatCodes.SaleConnectedTypePrefix, StringComparison.Ordinal))
            : AppStrings.RewardStatName(Code);
    public string PickerName => RewardStatCodes.TryGetChecklistItemId(Code, out int checklistItemId)
        ? AppStrings.ChecklistItemStatPickerName(UserLabel, ChecklistSection, checklistItemId)
        : RewardStatCodes.TryGetChecklistNumberId(Code, out int itemId)
        ? AppStrings.ChecklistNumberStatName(UserLabel, itemId)
        : Name;
}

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
    private readonly Action<Action> _dispatch;
    public PointsService(UploadLockService uploadLock, Action<Action>? dispatch = null)
    {
        _uploadLock = uploadLock;
        _dispatch = dispatch ?? MainThread.BeginInvokeOnMainThread;
    }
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
        int? callCategoryId = null;
        string? callCategoryName = null;
        if (statCode == RewardStatCodes.CallAttempt && clientId.HasValue)
        {
            var client = database.Table<Client>().FirstOrDefault(item =>
                item.Id == clientId.Value && item.Username == username);
            if (client != null)
            {
                callCategoryId = client.CategoryId ?? 0;
                if (client.CategoryId.HasValue)
                    callCategoryName = database.Table<ClientCategory>().FirstOrDefault(item =>
                        item.Id == client.CategoryId.Value && item.Username == username)?.Name;
            }
        }
        database.Insert(new StatOccurrence
        {
            Username = username, StatCode = statCode, ClientId = clientId,
            OccurredAt = utc, LocalDate = date,
            CallCategoryId = callCategoryId, CallCategoryName = callCategoryName
        });
        int total = 0;
        foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
            rule.TriggerCode == RewardTriggerCodes.Live && rule.StatCode == statCode &&
            rule.RuleType == RewardRuleTypes.PerUnit))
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
        foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
            rule.TriggerCode == RewardTriggerCodes.Live &&
            rule.RuleType != RewardRuleTypes.PerUnit &&
            (rule.StatCode == statCode || rule.DenominatorStatCode == statCode)))
        {
            total = checked(total + ReconcileDailyAward(database, username, rule, date, utc));
        }
        return total;
    }

    private static List<StatOccurrence> SaleOccurrences(Sale sale, IEnumerable<int> typeIds)
    {
        var result = new List<StatOccurrence>();
        void Add(string code, DateTime date) => result.Add(new StatOccurrence
        {
            Username = sale.Username, StatCode = code, SourceKind = code, SourceId = sale.Id,
            ClientId = sale.ArchivedClientId, OccurredAt = date,
            LocalDate = date.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        });
        Add(RewardStatCodes.SaleMade, sale.Date);
        foreach (int typeId in typeIds.Distinct()) Add(RewardStatCodes.ForSaleType(typeId), sale.Date);
        if (sale.StatusCode == SaleStatusValues.Connected && sale.ConnectedDate.HasValue)
        {
            Add(RewardStatCodes.SaleConnected, sale.ConnectedDate.Value);
            foreach (int typeId in typeIds.Distinct())
                Add(RewardStatCodes.ForConnectedSaleType(typeId), sale.ConnectedDate.Value);
        }
        return result;
    }

    internal static void BackfillSaleOccurrences(SQLiteConnection database, Sale sale,
        IEnumerable<int> typeIds)
    {
        foreach (var occurrence in SaleOccurrences(sale, typeIds))
            if (database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM stat_occurrences WHERE SourceKind = ? AND SourceId = ?",
                occurrence.SourceKind, sale.Id) == 0)
                database.Insert(occurrence);
    }

    internal void SyncSaleOccurrences(SQLiteConnection database, string username, int saleId,
        Sale? sale, IEnumerable<int> typeIds)
    {
        var old = database.Table<StatOccurrence>().Where(x =>
            x.Username == username && x.SourceId == saleId).ToList()
            .Where(x => x.SourceKind.StartsWith("sale_", StringComparison.Ordinal)).ToList();
        var next = sale == null ? new List<StatOccurrence>() : SaleOccurrences(sale, typeIds);
        var removed = old.Where(x => !next.Any(y => y.SourceKind == x.SourceKind &&
            y.LocalDate == x.LocalDate)).ToList();
        var added = next.Where(x => !old.Any(y => y.SourceKind == x.SourceKind &&
            y.LocalDate == x.LocalDate)).ToList();
        var affected = removed.Concat(added).Select(x => (x.LocalDate, x.StatCode)).Distinct().ToList();
        if (affected.Count == 0) return;
        foreach (var row in removed)
        {
            database.Execute("DELETE FROM point_events WHERE Username = ? AND SourceKind = ? AND SourceId = ?",
                username, row.SourceKind, saleId);
            database.Delete(row);
        }
        foreach (var row in added) database.Insert(row);

        var rules = EnsureRewardRules(database, username).Where(x => !x.IsDeleted && x.IsEnabled).ToList();
        foreach (var row in added)
            foreach (var rule in rules.Where(x => x.TriggerCode == RewardTriggerCodes.Live &&
                x.RuleType == RewardRuleTypes.PerUnit && x.StatCode == row.StatCode))
                database.Insert(new PointEvent
                {
                    Username = username, RuleId = rule.Id, ActionCode = row.StatCode,
                    StatCode = row.StatCode, ClientId = row.ClientId,
                    SourceKind = row.SourceKind, SourceId = saleId,
                    OccurredAt = row.OccurredAt ?? DateTime.UtcNow, LocalDate = row.LocalDate,
                    Points = rule.PointsPerUnit, PointsPerUnit = rule.PointsPerUnit,
                    Units = 1, TriggerCode = RewardTriggerCodes.Live,
                    RuleType = RewardRuleTypes.PerUnit
                });
        foreach (string date in affected.Select(x => x.LocalDate).Distinct())
        {
            var changedCodes = affected.Where(x => x.LocalDate == date).Select(x => x.StatCode).ToHashSet();
            foreach (var rule in rules.Where(x => x.TriggerCode == RewardTriggerCodes.Live &&
                x.RuleType != RewardRuleTypes.PerUnit &&
                (changedCodes.Contains(x.StatCode) || changedCodes.Contains(x.DenominatorStatCode))))
                ReconcileDailyAward(database, username, rule, date, DateTime.UtcNow);
            foreach (var completion in database.Table<ShiftChecklistCompletion>().Where(x =>
                x.Username == username && x.LocalDate == date).ToList())
                ReconcileChecklistAwards(database, username, completion.Section, date, true);
        }
    }

    internal void ReplaceArchiveOutcomeStat(SQLiteConnection database, string username,
        int clientId, DateTime archivedAt, string oldOutcome, string newOutcome)
    {
        string oldCode = RewardStatCodes.ForArchiveOutcome(oldOutcome);
        string newCode = RewardStatCodes.ForArchiveOutcome(newOutcome);
        string date = LocalDateCode(archivedAt);
        var oldOccurrence = database.Table<StatOccurrence>().Where(item =>
            item.Username == username && item.ClientId == clientId &&
            item.LocalDate == date && item.StatCode == oldCode).ToList()
            .OrderBy(item => Math.Abs(((item.OccurredAt ?? archivedAt) - archivedAt).Ticks))
            .FirstOrDefault();
        if (oldOccurrence != null)
        {
            oldOccurrence.StatCode = newCode;
            database.Update(oldOccurrence);
        }
        else
            database.Insert(new StatOccurrence { Username = username, ClientId = clientId,
                StatCode = newCode, LocalDate = date, OccurredAt = archivedAt });

        foreach (var old in database.Table<PointEvent>().Where(item =>
            item.Username == username && item.ClientId == clientId &&
            item.LocalDate == date && item.StatCode == oldCode &&
            item.TriggerCode == RewardTriggerCodes.Live && item.RuleId != null &&
            item.RuleType == RewardRuleTypes.PerUnit).ToList()
            .GroupBy(item => item.RuleId)
            .Select(group => group.OrderBy(item =>
                Math.Abs((item.OccurredAt - archivedAt).Ticks)).First()))
            database.Delete(old);

        var rules = EnsureRewardRules(database, username);
        foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
            rule.TriggerCode == RewardTriggerCodes.Live && rule.StatCode == newCode &&
            rule.RuleType == RewardRuleTypes.PerUnit))
            database.Insert(new PointEvent { Username = username, ClientId = clientId,
                ActionCode = newCode, StatCode = newCode, OccurredAt = archivedAt,
                LocalDate = date, RuleId = rule.Id, Units = 1,
                PointsPerUnit = rule.PointsPerUnit, Points = rule.PointsPerUnit,
                TriggerCode = RewardTriggerCodes.Live });

        foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
            rule.TriggerCode == RewardTriggerCodes.Live && rule.RuleType != RewardRuleTypes.PerUnit &&
            (rule.StatCode == oldCode || rule.StatCode == newCode ||
             rule.DenominatorStatCode == oldCode || rule.DenominatorStatCode == newCode)))
            ReconcileDailyAward(database, username, rule, date, archivedAt);

        foreach (var completion in database.Table<ShiftChecklistCompletion>().Where(item =>
            item.Username == username && item.LocalDate == date).ToList())
            foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
                rule.TriggerCode == RewardTriggerCodes.Checklist &&
                rule.ChecklistSection == completion.Section &&
                (rule.StatCode == oldCode || rule.StatCode == newCode ||
                 rule.DenominatorStatCode == oldCode || rule.DenominatorStatCode == newCode)))
            {
                int units = GetDailyStatCount(database, username, rule.StatCode, date);
                int denominator = rule.RuleType == RewardRuleTypes.Ratio
                    ? GetDailyStatCount(database, username, rule.DenominatorStatCode, date) : 0;
                UpsertDailyAward(database, username, rule, date, archivedAt, units, denominator);
            }
    }

    internal void NotifyPointsChanged(string username) =>
        _dispatch(() => PointsChanged?.Invoke(username));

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

    public async Task<IReadOnlyList<RewardStatOption>> GetStatOptionsAsync(
        ClientDatabaseService clientDatabase, string username)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        var items = await connection.Table<ShiftChecklistItem>()
            .Where(item => item.Username == username)
            .ToListAsync();
        var saleTypes = await connection.Table<SaleType>()
            .Where(item => item.Username == username).ToListAsync();
        return RewardStatCodes.Available
            .Select(code => new RewardStatOption(code, "", true))
            .Concat(items.OrderBy(item => item.Id).Select(item =>
                new RewardStatOption(RewardStatCodes.ForChecklistItem(item.Id), item.Text,
                    !item.IsDeleted, item.Section)))
            .Concat(items.OrderBy(item => item.Id).Select(item =>
                new RewardStatOption(RewardStatCodes.ForChecklistNumber(item.Id),
                    item.Text,
                    !item.IsDeleted && item.ItemType == ShiftChecklistItemTypes.Number)))
            .Concat(saleTypes.OrderBy(item => item.SortOrder).ThenBy(item => item.Id)
                .SelectMany(item => new[]
                {
                    new RewardStatOption(RewardStatCodes.ForSaleType(item.Id), item.Name, true),
                    new RewardStatOption(RewardStatCodes.ForConnectedSaleType(item.Id), item.Name, true)
                }))
            .ToList();
    }

    public async Task<IReadOnlyList<RewardRule>> GetRulesUsingNumberItemAsync(
        ClientDatabaseService clientDatabase, string username, int itemId)
    {
        string statCode = RewardStatCodes.ForChecklistNumber(itemId);
        var rules = await GetRulesAsync(clientDatabase, username);
        return rules.Where(rule => rule.IsEnabled &&
            (rule.StatCode == statCode || rule.DenominatorStatCode == statCode)).ToList();
    }

    internal void DisableRulesUsingNumberItem(SQLiteConnection database,
        string username, int itemId)
    {
        EnsureRewardRules(database, username);
        string statCode = RewardStatCodes.ForChecklistNumber(itemId);
        database.Execute("UPDATE reward_rules SET IsEnabled = 0 WHERE Username = ? AND (StatCode = ? OR DenominatorStatCode = ?)",
            username, statCode, statCode);
        RewardRuleSetService.CaptureChange(database, username);
    }

    public async Task AddRuleAsync(ClientDatabaseService clientDatabase,
        string username, string statCode, string triggerCode,
        string checklistSection, int pointsPerUnit)
    {
        await AddRuleAsync(clientDatabase, username, new RewardRule
        {
            StatCode = statCode, TriggerCode = triggerCode,
            ChecklistSection = checklistSection, PointsPerUnit = pointsPerUnit
        });
    }

    public async Task AddRuleAsync(ClientDatabaseService clientDatabase,
        string username, RewardRule rule)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            ValidateRule(database, username, rule);
            var rules = EnsureRewardRules(database, username);
            rule.Username = username;
            rule.ChecklistSection = rule.TriggerCode == RewardTriggerCodes.Checklist ? rule.ChecklistSection : "";
            rule.IsEnabled = true;
            rule.SortOrder = rules.Count == 0 ? 0 : rules.Max(item => item.SortOrder) + 1;
            database.Insert(rule);
            RewardRuleSetService.CaptureChange(database, username);
        });
        NotifyPointsChanged(username);
    }

    public async Task UpdateRuleAsync(ClientDatabaseService clientDatabase,
        string username, RewardRule updated)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            ValidateRule(database, username, updated);
            EnsureRewardRules(database, username);
            var existing = database.Table<RewardRule>()
                .FirstOrDefault(rule => rule.Id == updated.Id && rule.Username == username && !rule.IsDeleted)
                ?? throw new InvalidOperationException(AppStrings.RewardRuleMissing);
            existing.StatCode = updated.StatCode;
            existing.Purpose = updated.Purpose;
            existing.TriggerCode = updated.TriggerCode;
            existing.ChecklistSection = updated.TriggerCode == RewardTriggerCodes.Checklist
                ? updated.ChecklistSection : "";
            existing.PointsPerUnit = updated.PointsPerUnit;
            existing.RuleType = updated.RuleType;
            existing.DenominatorStatCode = updated.DenominatorStatCode;
            existing.Percentage = updated.Percentage;
            existing.PointsPerPercentagePoint = updated.PointsPerPercentagePoint;
            existing.MinimumPercentage = updated.MinimumPercentage;
            existing.MaximumPercentage = updated.MaximumPercentage;
            existing.FlatBonus = updated.FlatBonus;
            existing.TargetCount = updated.TargetCount;
            existing.TargetPercentage = updated.TargetPercentage;
            existing.GoalPoints = updated.GoalPoints;
            existing.IsEnabled = updated.IsEnabled;
            database.Update(existing);
            RewardRuleSetService.CaptureChange(database, username);
        });
        NotifyPointsChanged(username);
    }

    public async Task DeleteRuleAsync(ClientDatabaseService clientDatabase,
        string username, int ruleId)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            EnsureRewardRules(database, username);
            database.Execute(
                "UPDATE reward_rules SET IsDeleted = 1, IsEnabled = 0 WHERE Id = ? AND Username = ?",
                ruleId, username);
            RewardRuleSetService.CaptureChange(database, username);
        });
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
            RewardRuleSetService.CaptureChange(database, username);
        });
        NotifyPointsChanged(username);
    }

    public Task<IReadOnlyList<RulePointBreakdown>> GetTodayBreakdownAsync(
        ClientDatabaseService clientDatabase, string username) =>
        GetDayBreakdownAsync(clientDatabase, username, DateTime.Today);

    public async Task<IReadOnlyList<RulePointBreakdown>> GetDayBreakdownAsync(
        ClientDatabaseService clientDatabase, string username, DateTime localDate)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        string date = localDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var events = await connection.Table<PointEvent>()
            .Where(item => item.Username == username && item.LocalDate == date)
            .ToListAsync();
        return events.GroupBy(item => new
            { item.RuleId, item.StatCode, item.TriggerCode, item.PointsPerUnit,
                item.RuleType, item.DenominatorStatCode, item.DenominatorCount,
                item.RatioPercent, item.TargetCount, item.Percentage,
                item.PointsPerPercentagePoint, item.TargetPercentage,
                item.MaximumPercentage })
            .Select(group => new RulePointBreakdown(group.Key.RuleId,
                group.Key.StatCode, group.Key.TriggerCode,
                group.Sum(item => item.Units), group.Key.PointsPerUnit,
                group.Sum(item => item.Points), group.Key.RuleType,
                group.Key.DenominatorStatCode, group.Key.DenominatorCount,
                group.Key.RatioPercent, group.Key.TargetCount,
                group.Key.Percentage, group.Key.PointsPerPercentagePoint,
                group.Key.TargetPercentage, group.Key.MaximumPercentage))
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
                int denominator = rule.RuleType == RewardRuleTypes.Ratio
                    ? GetDailyStatCount(database, username, rule.DenominatorStatCode, date,
                        completingSection: section) : 0;
                var award = CalculateAward(rule, units, denominator);
                return new ChecklistRulePreview(rule, units, award.Points,
                    denominator, award.RatioPercent);
            }).ToList();
        });
        return result;
    }

    public Task<IReadOnlyList<TodayRuleProgress>> GetTodayRuleProgressAsync(
        ClientDatabaseService clientDatabase, string username) =>
        GetDayRuleProgressAsync(clientDatabase, username, DateTime.Today);

    public async Task<IReadOnlyList<TodayRuleProgress>> GetDayRuleProgressAsync(
        ClientDatabaseService clientDatabase, string username, DateTime localDate)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        string date = localDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        List<TodayRuleProgress> result = [];
        await connection.RunInTransactionAsync(database =>
        {
            var rules = database.Table<RewardRule>()
                .Where(rule => rule.Username == username && !rule.IsDeleted)
                .ToList();
            var awarded = database.Table<PointEvent>()
                .Where(item => item.Username == username && item.LocalDate == date &&
                    item.RuleId != null)
                .ToList()
                .GroupBy(item => item.RuleId!.Value)
                .ToDictionary(group => group.Key, group => group.Sum(item => item.Points));
            result = rules.OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id)
                .Select(rule =>
                {
                    int units = GetDailyStatCount(database, username, rule.StatCode, date);
                    int denominator = rule.RuleType == RewardRuleTypes.Ratio
                        ? GetDailyStatCount(database, username, rule.DenominatorStatCode, date) : 0;
                    var award = CalculateAward(rule, units, denominator);
                    string goalProgress = rule.RuleType == RewardRuleTypes.DailyGoal &&
                        rule.TargetCount > 0
                        ? (100m * units / rule.TargetCount).ToString(CultureInfo.InvariantCulture)
                        : "";
                    return new TodayRuleProgress(rule, units, denominator,
                        award.RatioPercent, goalProgress, award.Points,
                        awarded.GetValueOrDefault(rule.Id));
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
            foreach (var rule in EnsureRewardRules(database, username).Where(rule =>
                !rule.IsDeleted && rule.IsEnabled && rule.TriggerCode == RewardTriggerCodes.Live &&
                rule.RuleType != RewardRuleTypes.PerUnit &&
                (rule.StatCode == completionStat || rule.DenominatorStatCode == completionStat)))
                ReconcileDailyAward(database, username, rule, date, DateTime.UtcNow);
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
        var activeIds = rules.Select(rule => rule.Id).ToHashSet();
        foreach (var old in database.Table<PointEvent>().Where(item =>
            item.Username == username && item.LocalDate == date &&
            item.TriggerCode == RewardTriggerCodes.Checklist &&
            item.ChecklistSection == section).ToList())
            if (old.RuleId == null || !activeIds.Contains(old.RuleId.Value))
                database.Delete(old);
        foreach (var rule in rules)
        {
            int units = GetDailyStatCount(database, username, rule.StatCode, date);
            int denominator = rule.RuleType == RewardRuleTypes.Ratio
                ? GetDailyStatCount(database, username, rule.DenominatorStatCode, date) : 0;
            UpsertDailyAward(database, username, rule, date, DateTime.UtcNow, units, denominator);
        }
    }

    internal void ReconcileNumberStat(SQLiteConnection database, string username,
        int itemId, string date)
    {
        string statCode = RewardStatCodes.ForChecklistNumber(itemId);
        foreach (var rule in EnsureRewardRules(database, username).Where(rule =>
            !rule.IsDeleted && rule.IsEnabled && rule.TriggerCode == RewardTriggerCodes.Live &&
            (rule.StatCode == statCode || rule.DenominatorStatCode == statCode)))
            ReconcileDailyAward(database, username, rule, date, DateTime.UtcNow);

        foreach (var completion in database.Table<ShiftChecklistCompletion>().Where(item =>
            item.Username == username && item.LocalDate == date).ToList())
            ReconcileChecklistAwards(database, username, completion.Section, date, true);
    }

    internal void ReconcileChecklistItemStat(SQLiteConnection database, string username,
        int itemId, string date, bool isChecked)
    {
        string code = RewardStatCodes.ForChecklistItem(itemId);
        var existing = database.Table<StatOccurrence>().FirstOrDefault(row =>
            row.Username == username && row.StatCode == code && row.LocalDate == date);
        if (!isChecked)
            database.Execute("DELETE FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                username, code, date);
        else if (existing == null)
            database.Insert(new StatOccurrence
            {
                Username = username, StatCode = code, LocalDate = date,
                OccurredAt = DateTime.UtcNow, SourceKind = code, SourceId = itemId
            });
        RefreshChecklistItemAwards(database, username, itemId, date);
    }

    internal void RefreshChecklistItemAwards(SQLiteConnection database, string username,
        int itemId, string date)
    {
        string code = RewardStatCodes.ForChecklistItem(itemId);
        database.Execute("DELETE FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ? AND TriggerCode = ?",
            username, code, date, RewardTriggerCodes.Live);
        int units = GetDailyStatCount(database, username, code, date);
        var rules = EnsureRewardRules(database, username);
        if (units > 0)
            foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
                rule.TriggerCode == RewardTriggerCodes.Live &&
                rule.RuleType == RewardRuleTypes.PerUnit && rule.StatCode == code))
                database.Insert(new PointEvent
                {
                    Username = username, RuleId = rule.Id, ActionCode = code, StatCode = code,
                    LocalDate = date, OccurredAt = DateTime.UtcNow, Units = units,
                    PointsPerUnit = rule.PointsPerUnit,
                    Points = checked(units * rule.PointsPerUnit),
                    TriggerCode = RewardTriggerCodes.Live
                });
        foreach (var rule in rules.Where(rule => !rule.IsDeleted && rule.IsEnabled &&
            rule.TriggerCode == RewardTriggerCodes.Live &&
            rule.RuleType != RewardRuleTypes.PerUnit &&
            (rule.StatCode == code || rule.DenominatorStatCode == code)))
            ReconcileDailyAward(database, username, rule, date, DateTime.UtcNow);
        foreach (var completion in database.Table<ShiftChecklistCompletion>().Where(item =>
            item.Username == username && item.LocalDate == date).ToList())
            ReconcileChecklistAwards(database, username, completion.Section, date, true);
    }

    public async Task<IReadOnlyList<RewardRule>> GetRulesUsingChecklistItemAsync(
        ClientDatabaseService clientDatabase, string username, int itemId)
    {
        string code = RewardStatCodes.ForChecklistItem(itemId);
        return (await GetRulesAsync(clientDatabase, username))
            .Where(rule => rule.StatCode == code || rule.DenominatorStatCode == code).ToList();
    }

    public async Task SetChecklistItemPointsAsync(ClientDatabaseService clientDatabase,
        string username, int itemId, int? points)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            var item = database.Table<ShiftChecklistItem>().FirstOrDefault(candidate =>
                candidate.Id == itemId && candidate.Username == username && !candidate.IsDeleted)
                ?? throw new InvalidOperationException(AppStrings.RewardRuleInvalid);
            var rules = EnsureRewardRules(database, username);
            string code = RewardStatCodes.ForChecklistItem(itemId);
            var rule = rules.FirstOrDefault(candidate => !candidate.IsDeleted &&
                candidate.StatCode == code && candidate.RuleType == RewardRuleTypes.PerUnit &&
                candidate.TriggerCode == RewardTriggerCodes.Live);
            if (rule == null && points.HasValue)
            {
                rule = new RewardRule
                {
                    Username = username, StatCode = code, RuleType = RewardRuleTypes.PerUnit,
                    TriggerCode = RewardTriggerCodes.Live, IsEnabled = true,
                    PointsPerUnit = points.Value,
                    Purpose = item.Text,
                    SortOrder = rules.Count == 0 ? 0 : rules.Max(candidate => candidate.SortOrder) + 1
                };
                database.Insert(rule);
            }
            else if (rule != null)
            {
                rule.IsEnabled = points.HasValue;
                if (points.HasValue) rule.PointsPerUnit = points.Value;
                rule.Purpose = item.Text;
                database.Update(rule);
            }
            RewardRuleSetService.CaptureChange(database, username);
            string today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            RefreshChecklistItemAwards(database, username, itemId, today);
        });
        NotifyPointsChanged(username);
    }

    internal void DisableRulesUsingChecklistItem(SQLiteConnection database,
        string username, int itemId)
    {
        string code = RewardStatCodes.ForChecklistItem(itemId);
        database.Execute("UPDATE reward_rules SET IsEnabled = 0 WHERE Username = ? AND (StatCode = ? OR DenominatorStatCode = ?)",
            username, code, code);
        RewardRuleSetService.CaptureChange(database, username);
    }

    private static int ReconcileDailyAward(SQLiteConnection database, string username,
        RewardRule rule, string date, DateTime utc)
    {
        int units = GetDailyStatCount(database, username, rule.StatCode, date);
        int denominator = rule.RuleType == RewardRuleTypes.Ratio
            ? GetDailyStatCount(database, username, rule.DenominatorStatCode, date) : 0;
        return UpsertDailyAward(database, username, rule, date, utc, units, denominator);
    }

    private static int UpsertDailyAward(SQLiteConnection database, string username,
        RewardRule rule, string date, DateTime utc, int units, int denominator)
    {
        var award = CalculateAward(rule, units, denominator);
        bool numberRule = RewardStatCodes.TryGetChecklistNumberId(rule.StatCode, out _);
        var existing = database.Table<PointEvent>().FirstOrDefault(item =>
            item.Username == username && item.RuleId == rule.Id && item.LocalDate == date &&
            (item.TriggerCode == RewardTriggerCodes.Checklist ||
                (numberRule && item.StatCode == rule.StatCode) ||
                item.RuleType == RewardRuleTypes.PercentOfStat ||
                item.RuleType == RewardRuleTypes.Ratio ||
                item.RuleType == RewardRuleTypes.DailyGoal));
        int prior = existing?.Points ?? 0;
        var pointEvent = existing ?? new PointEvent
        {
            Username = username, RuleId = rule.Id, LocalDate = date, VersionId = 0
        };
        pointEvent.ActionCode = rule.StatCode;
        pointEvent.StatCode = rule.StatCode;
        pointEvent.OccurredAt = utc;
        pointEvent.Units = units;
        pointEvent.PointsPerUnit = rule.PointsPerUnit;
        pointEvent.Points = award.Points;
        pointEvent.TriggerCode = rule.TriggerCode;
        pointEvent.ChecklistSection = rule.ChecklistSection;
        pointEvent.RuleType = rule.RuleType;
        pointEvent.DenominatorStatCode = rule.DenominatorStatCode;
        pointEvent.NumeratorCount = units;
        pointEvent.DenominatorCount = denominator;
        pointEvent.RatioPercent = award.RatioPercent;
        pointEvent.TargetCount = rule.TargetCount;
        pointEvent.Percentage = rule.Percentage;
        pointEvent.PointsPerPercentagePoint = rule.PointsPerPercentagePoint;
        pointEvent.MinimumPercentage = rule.MinimumPercentage;
        pointEvent.MaximumPercentage = rule.MaximumPercentage;
        pointEvent.FlatBonus = rule.FlatBonus;
        pointEvent.TargetPercentage = rule.TargetPercentage;
        pointEvent.GoalPoints = rule.GoalPoints;
        if (existing == null) database.Insert(pointEvent);
        else database.Update(pointEvent);
        return checked(pointEvent.Points - prior);
    }

    internal static (int Points, string RatioPercent) CalculateAward(
        RewardRule rule, int units, int denominator)
    {
        decimal points;
        decimal ratioPercent = denominator == 0 ? 0 : 100m * units / denominator;
        bool isCapped = rule.RuleType == RewardRuleTypes.Ratio &&
            !string.IsNullOrEmpty(rule.MaximumPercentage) && denominator > 0 &&
            ratioPercent > ParseDecimal(rule.MaximumPercentage);
        if (isCapped) ratioPercent = ParseDecimal(rule.MaximumPercentage);
        switch (rule.RuleType)
        {
            case RewardRuleTypes.PercentOfStat:
                points = units * ParseDecimal(rule.Percentage) / 100m;
                break;
            case RewardRuleTypes.Ratio:
                if (denominator == 0 ||
                    (!string.IsNullOrEmpty(rule.MinimumPercentage) &&
                        (isCapped
                            ? ratioPercent < ParseDecimal(rule.MinimumPercentage)
                            : 100m * units < denominator * ParseDecimal(rule.MinimumPercentage))))
                    points = 0;
                else
                    points = (isCapped
                        ? ratioPercent * ParseDecimal(rule.PointsPerPercentagePoint)
                        : 100m * units * ParseDecimal(rule.PointsPerPercentagePoint) / denominator) +
                        (string.IsNullOrEmpty(rule.MinimumPercentage) ? 0 : rule.FlatBonus);
                break;
            case RewardRuleTypes.DailyGoal:
                points = rule.TargetCount > 0 &&
                    100m * units >= rule.TargetCount * ParseDecimal(rule.TargetPercentage)
                    ? rule.GoalPoints : 0;
                break;
            default:
                points = checked(units * rule.PointsPerUnit);
                break;
        }
        return (checked((int)decimal.Floor(points)),
            rule.RuleType == RewardRuleTypes.Ratio && denominator > 0
                ? ratioPercent.ToString(CultureInfo.InvariantCulture) : "");
    }

    private static bool TryDecimal(string value, out decimal number) =>
        decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

    private static decimal ParseDecimal(string value) =>
        decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static void ValidateRule(SQLiteConnection database, string username, RewardRule rule)
    {
        if (!IsValidStat(database, username, rule.StatCode) ||
            (rule.TriggerCode != RewardTriggerCodes.Live && rule.TriggerCode != RewardTriggerCodes.Checklist) ||
            (rule.TriggerCode == RewardTriggerCodes.Checklist &&
                rule.ChecklistSection is not (ShiftChecklistSections.Start or ShiftChecklistSections.End)) ||
            rule.RuleType is not (RewardRuleTypes.PerUnit or RewardRuleTypes.PercentOfStat or
                RewardRuleTypes.Ratio or RewardRuleTypes.DailyGoal) ||
            (rule.RuleType == RewardRuleTypes.Ratio &&
                (!IsValidStat(database, username, rule.DenominatorStatCode) ||
                    !TryDecimal(rule.PointsPerPercentagePoint, out _) ||
                    (!string.IsNullOrEmpty(rule.MinimumPercentage) && !TryDecimal(rule.MinimumPercentage, out _)) ||
                    (!string.IsNullOrEmpty(rule.MaximumPercentage) && !TryDecimal(rule.MaximumPercentage, out _)))) ||
            (rule.RuleType == RewardRuleTypes.PercentOfStat && !TryDecimal(rule.Percentage, out _)) ||
            (rule.RuleType == RewardRuleTypes.DailyGoal &&
                (rule.TargetCount <= 0 || !TryDecimal(rule.TargetPercentage, out _))))
            throw new InvalidOperationException(AppStrings.RewardRuleInvalid);
    }

    private static bool IsValidStat(SQLiteConnection database, string username, string code)
    {
        if (RewardStatCodes.Available.Contains(code)) return true;
        if (RewardStatCodes.TryGetChecklistItemId(code, out int checklistItemId))
            return database.Table<ShiftChecklistItem>().Any(item =>
                item.Id == checklistItemId && item.Username == username && !item.IsDeleted);
        if (RewardStatCodes.TryGetSaleTypeId(code, out int typeId))
            return database.Table<SaleType>().Any(item => item.Id == typeId && item.Username == username);
        return RewardStatCodes.TryGetChecklistNumberId(code, out int itemId) &&
            database.Table<ShiftChecklistItem>().FirstOrDefault(item =>
                item.Id == itemId && item.Username == username && !item.IsDeleted &&
                item.ItemType == ShiftChecklistItemTypes.Number) != null;
    }

    internal static string LocalDateCode(DateTime storedUtc) =>
        (storedUtc.Kind == DateTimeKind.Utc ? storedUtc
            : DateTime.SpecifyKind(storedUtc, DateTimeKind.Utc))
        .ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static int GetDailyStatCount(SQLiteConnection database,
        string username, string statCode, string date, string? completingSection = null)
    {
        if (RewardStatCodes.TryGetChecklistNumberId(statCode, out int itemId))
            return database.ExecuteScalar<int?>(
                "SELECT Value FROM shift_checklist_numbers WHERE Username = ? AND ChecklistItemId = ? AND LocalDate = ?",
                username, itemId, date) ?? 0;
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
        if (rules.Count > 0)
        {
            RewardRuleSetService.EnsureInitial(database, username);
            return rules;
        }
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
        RewardRuleSetService.EnsureInitial(database, username);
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
