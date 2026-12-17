using System.Globalization;
using Specter.Models;
using SQLite;

namespace Specter.Services;

public static class PointActionCodes
{
    public const string CallAttempt = "call_attempt";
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

public sealed record RecalculationPreview(int BeforeTotal, int AfterTotal);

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
        var version = EnsureActiveVersion(database, username);
        var rule = database.Table<ScoringRule>()
            .FirstOrDefault(candidate =>
                candidate.VersionId == version.Id &&
                candidate.ActionCode == actionCode);
        int points = rule?.Points ?? 0;
        DateTime utc = occurredAtUtc.Kind == DateTimeKind.Utc
            ? occurredAtUtc
            : occurredAtUtc.ToUniversalTime();
        database.Insert(new PointEvent
        {
            Username = username,
            ActionCode = actionCode,
            ClientId = clientId,
            OccurredAt = utc,
            LocalDate = utc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            VersionId = version.Id,
            Points = points
        });
        return points;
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
            "SELECT COUNT(*) FROM point_events WHERE Username = ? AND ActionCode = ? AND LocalDate = ?",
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
            "SELECT LocalDate, SUM(Points) AS Points FROM point_events WHERE Username = ? GROUP BY LocalDate ORDER BY LocalDate",
            username);
        var dailyTotals = rows
            .Select(row => new
            {
                Date = DateTime.ParseExact(
                    row.LocalDate,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                row.Points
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
            int activeDays = days.Count(item => item.Points > 0);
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

    public async Task<RecalculationPreview> GetRecalculationPreviewAsync(
        ClientDatabaseService clientDatabase,
        string username,
        int versionId)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await EnsureUserVersionAsync(connection, username);
        var version = await connection.Table<ScoringVersion>()
            .Where(candidate => candidate.Id == versionId && candidate.Username == username)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("The scoring version no longer exists.");
        var rules = (await connection.Table<ScoringRule>()
            .Where(rule => rule.VersionId == version.Id)
            .ToListAsync())
            .ToDictionary(rule => rule.ActionCode, rule => rule.Points);
        var events = await connection.Table<PointEvent>()
            .Where(pointEvent => pointEvent.Username == username)
            .ToListAsync();
        return new RecalculationPreview(
            events.Sum(pointEvent => pointEvent.Points),
            events.Sum(pointEvent => rules.GetValueOrDefault(pointEvent.ActionCode)));
    }

    public async Task RecalculateHistoryAsync(
        ClientDatabaseService clientDatabase,
        string username,
        int versionId)
    {
        var connection = await clientDatabase.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            int versionCount = database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM scoring_versions WHERE Id = ? AND Username = ?",
                versionId,
                username);
            if (versionCount != 1)
                throw new InvalidOperationException("The scoring version no longer exists.");
            var rules = database.Table<ScoringRule>()
                .Where(rule => rule.VersionId == versionId)
                .ToList()
                .ToDictionary(rule => rule.ActionCode, rule => rule.Points);
            var events = database.Table<PointEvent>()
                .Where(pointEvent => pointEvent.Username == username)
                .ToList();
            foreach (var pointEvent in events)
            {
                pointEvent.VersionId = versionId;
                pointEvent.Points = rules.GetValueOrDefault(pointEvent.ActionCode);
                database.Update(pointEvent);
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

    private async Task EnsureUserVersionAsync(
        ISQLiteAsyncConnection connection,
        string username)
    {
        if (_uploadLock.IsLocked) return;
        await connection.RunInTransactionAsync(database =>
            EnsureActiveVersion(database, username));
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
    }
}
