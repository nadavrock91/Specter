using Specter.Models;
using SQLite;

namespace Specter.Services;

public enum LeadAgingBucket
{
    Today,
    OneDay,
    TwoToThreeDays,
    FourToSixDays,
    SevenOrMoreDays
}

public readonly record struct LeadAging(
    int? DaysSinceCall,
    LeadAgingBucket Bucket);

public static class ArchiveOutcomeValues
{
    public const string Sold = "sold";
    public const string NotSold = "not_sold";
    public const string NotALead = "not_a_lead";
    public const string SoldByAnother = "sold_by_another";
    public const string AutoNoContact = "auto_no_contact";
    public const string Unknown = "unknown";
}

public sealed record ArchiveLeadChange(
    Client Client,
    bool Called,
    string Outcome,
    string Conducts,
    IReadOnlyList<int>? SaleTypeIds = null,
    IReadOnlyList<int>? SaleConductIds = null);

public sealed record PostponeLeadChange(
    Client Client,
    bool Called,
    DateTime ScheduledDate);

public sealed record CategoryUsageCounts(int LeadCount, int ObjectionCallCount);

public class ClientDatabaseService
{
    private readonly PointsService _points;
    internal PointsService Points => _points;
    private readonly ISpecterDataPathProvider _paths;
    private readonly UploadLockService _uploadLock;
    private SQLiteAsyncConnection? _db;
    private bool _isInitialized = false;
    private static readonly SemaphoreSlim _initLock = new(1, 1);
    private string? _dbPassword;

    public string DatabasePath => Path.Combine(_paths.DataDirectory, "specter_clients.db");

    public bool HasPassword => !string.IsNullOrEmpty(_dbPassword);

    public ClientDatabaseService(
        PointsService points,
        ISpecterDataPathProvider paths,
        UploadLockService uploadLock)
    {
        _points = points;
        _paths = paths;
        _uploadLock = uploadLock;
    }

    public void SetPassword(string password)
    {
        _dbPassword = password;
    }

    public async Task<bool> TryOpenWithPasswordAsync(string password)
    {
        if (!File.Exists(DatabasePath))
        {
            if (_paths.AllowDatabaseCreation)
                return true;

            var exception = new FileNotFoundException(
                AppStrings.OperationalDatabaseNotFound,
                DatabasePath);
            System.Diagnostics.Debug.WriteLine(
                $"[Database.PasswordCheck] specter_clients.db: {exception.Message}");
            throw new DatabaseAccessException(exception.Message, exception);
        }

        return await SQLiteConnectionSetup.CheckPasswordAsync(
            DatabasePath,
            password);
    }

    public async Task CloseAndClearAsync()
    {
        await CloseConnectionAsync();
        _dbPassword = null;
    }

    public async Task CloseConnectionAsync()
    {
        if (_db != null)
        {
            await _db.CloseAsync();
            _db = null;
        }
        _isInitialized = false;
    }

    public async Task<ISQLiteAsyncConnection> GetConnectionAsync()
    {
        await InitAsync();
        return _db!;
    }

    private async Task InitAsync()
    {
        if (_isInitialized && _db != null) return;

        if (string.IsNullOrEmpty(_dbPassword))
            throw new InvalidOperationException(
                "Client database password not set. Call SetPassword() before opening.");
        if (!_paths.AllowDatabaseCreation && !File.Exists(DatabasePath))
            throw new FileNotFoundException("The operational database was not found.", DatabasePath);

        await _initLock.WaitAsync();
        try
        {
            if (_isInitialized && _db != null) return;
            var options = new SQLiteConnectionString(DatabasePath,
                storeDateTimeAsTicks: false, key: _dbPassword);
            _db = new SQLiteAsyncConnection(options);
            await SQLiteConnectionSetup.ConfigureAsync(_db);

            // Add the column before sqlite-net's automatic schema migration so
            // existing rows and future inserts both get a non-null zero default.
            await _db.RunInTransactionAsync(conn =>
            {
                var columns = conn.GetTableInfo("clients");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.CallAttemptCount)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN CallAttemptCount INTEGER NOT NULL DEFAULT 0");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "Title"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN Title TEXT NOT NULL DEFAULT ''");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "ScheduledDate"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN ScheduledDate TEXT");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "ClosingChance"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN ClosingChance INTEGER NOT NULL DEFAULT 50");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "IsArchived"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN IsArchived INTEGER NOT NULL DEFAULT 0");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "ArchivedAt"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN ArchivedAt TEXT");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "IsExpired"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN IsExpired INTEGER NOT NULL DEFAULT 0");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.IsMustCall)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN IsMustCall INTEGER NOT NULL DEFAULT 0");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.MustCallSetAt)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN MustCallSetAt TEXT");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.LabelId)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN LabelId INTEGER");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "ExpiredAt"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN ExpiredAt TEXT");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.LookoutId)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN LookoutId INTEGER");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.LookoutAddedAt)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN LookoutAddedAt TEXT");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.LookoutNote)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN LookoutNote TEXT NOT NULL DEFAULT ''");
                // Category table
                conn.CreateTable<ClientCategory>();
                // Category FK migration on clients
                if (columns.Count > 0 && !columns.Any(c => c.Name == "CategoryId"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN CategoryId INTEGER");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "CreatedAt"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT '2000-01-01 00:00:00'");
                if (columns.Count > 0 && !columns.Any(c => c.Name == "ArchiveOutcome"))
                    conn.Execute("ALTER TABLE clients ADD COLUMN ArchiveOutcome TEXT NOT NULL DEFAULT ''");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.LastCalledDate)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN LastCalledDate TEXT");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.AutoArchiveEnabled)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN AutoArchiveEnabled INTEGER NOT NULL DEFAULT 0");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.AutoArchiveDays)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN AutoArchiveDays INTEGER");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.AutoArchiveResetAt)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN AutoArchiveResetAt TEXT");
                if (columns.Count > 0 && !columns.Any(c => c.Name == nameof(Client.SaleConducs)))
                    conn.Execute("ALTER TABLE clients ADD COLUMN SaleConducs TEXT NOT NULL DEFAULT ''");
                var checklistColumns = conn.GetTableInfo("shift_checklist_items");
                if (checklistColumns.Count > 0 && !checklistColumns.Any(c => c.Name == nameof(ShiftChecklistItem.StylePresetId)))
                    conn.Execute("ALTER TABLE shift_checklist_items ADD COLUMN StylePresetId INTEGER");
                if (checklistColumns.Count > 0 && !checklistColumns.Any(c => c.Name == nameof(ShiftChecklistItem.CustomFillColor)))
                    conn.Execute("ALTER TABLE shift_checklist_items ADD COLUMN CustomFillColor TEXT");
                if (checklistColumns.Count > 0 && !checklistColumns.Any(c => c.Name == nameof(ShiftChecklistItem.CustomFontColor)))
                    conn.Execute("ALTER TABLE shift_checklist_items ADD COLUMN CustomFontColor TEXT");
                if (checklistColumns.Count > 0 && !checklistColumns.Any(c => c.Name == nameof(ShiftChecklistItem.ItemType)))
                    conn.Execute("ALTER TABLE shift_checklist_items ADD COLUMN ItemType TEXT NOT NULL DEFAULT 'tick'");
                if (checklistColumns.Count > 0 && !checklistColumns.Any(c => c.Name == nameof(ShiftChecklistItem.IsDeleted)))
                    conn.Execute("ALTER TABLE shift_checklist_items ADD COLUMN IsDeleted INTEGER NOT NULL DEFAULT 0");
                conn.CreateTable<StylePreset>();
                conn.CreateTable<LeadColorLabel>();
                conn.CreateTable<ShiftChecklistItem>();
                conn.CreateTable<ShiftChecklistCheck>();
                conn.CreateTable<ShiftChecklistNumber>();
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_shift_checklist_numbers_item_date ON shift_checklist_numbers (ChecklistItemId, LocalDate)");
                conn.CreateTable<ShiftChecklistCompletion>();
                conn.CreateTable<ShiftChecklistSectionStyle>();
                conn.CreateTable<Objection>();
                conn.CreateTable<ObjectionCall>();
                conn.CreateTable<ObjectionResponse>();
                var objectionEventColumns = conn.GetTableInfo("objection_events");
                bool addedResponseId = objectionEventColumns.Count > 0 &&
                    !objectionEventColumns.Any(c => c.Name == nameof(ObjectionEvent.ResponseId));
                if (addedResponseId)
                    conn.Execute("ALTER TABLE objection_events ADD COLUMN ResponseId INTEGER");
                conn.CreateTable<ObjectionEvent>();
                if (addedResponseId)
                    MigrateObjectionResponses(conn);
                conn.CreateTable<Lookout>();
                conn.CreateTable<ScoringVersion>();
                conn.CreateTable<ScoringRule>();
                var pointColumns = conn.GetTableInfo("point_events");
                if (pointColumns.Count > 0)
                {
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.RuleId)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN RuleId INTEGER");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.StatCode)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN StatCode TEXT NOT NULL DEFAULT ''");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.Units)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN Units INTEGER NOT NULL DEFAULT 1");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.PointsPerUnit)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN PointsPerUnit INTEGER NOT NULL DEFAULT 0");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.TriggerCode)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN TriggerCode TEXT NOT NULL DEFAULT 'live'");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.ChecklistSection)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN ChecklistSection TEXT NOT NULL DEFAULT ''");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.SourceKind)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN SourceKind TEXT NOT NULL DEFAULT ''");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.SourceId)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN SourceId INTEGER");
                    if (!pointColumns.Any(c => c.Name == nameof(PointEvent.MaximumPercentage)))
                        conn.Execute("ALTER TABLE point_events ADD COLUMN MaximumPercentage TEXT NOT NULL DEFAULT ''");
                    foreach (var column in new[] { "RuleType", "DenominatorStatCode", "RatioPercent", "Percentage", "PointsPerPercentagePoint", "MinimumPercentage", "TargetPercentage" })
                        if (!pointColumns.Any(c => c.Name == column))
                            conn.Execute($"ALTER TABLE point_events ADD COLUMN {column} TEXT NOT NULL DEFAULT ''");
                    foreach (var column in new[] { "NumeratorCount", "DenominatorCount", "TargetCount", "FlatBonus", "GoalPoints" })
                        if (!pointColumns.Any(c => c.Name == column))
                            conn.Execute($"ALTER TABLE point_events ADD COLUMN {column} INTEGER NOT NULL DEFAULT 0");
                }
                conn.CreateTable<PointEvent>();
                var rewardColumns = conn.GetTableInfo("reward_rules");
                if (rewardColumns.Count > 0)
                {
                    if (!rewardColumns.Any(c => c.Name == nameof(RewardRule.Purpose)))
                        conn.Execute("ALTER TABLE reward_rules ADD COLUMN Purpose TEXT NOT NULL DEFAULT ''");
                    if (!rewardColumns.Any(c => c.Name == nameof(RewardRule.MaximumPercentage)))
                        conn.Execute("ALTER TABLE reward_rules ADD COLUMN MaximumPercentage TEXT NOT NULL DEFAULT ''");
                    foreach (var column in new[] { "RuleType", "DenominatorStatCode", "Percentage", "PointsPerPercentagePoint", "MinimumPercentage", "TargetPercentage" })
                        if (!rewardColumns.Any(c => c.Name == column))
                            conn.Execute($"ALTER TABLE reward_rules ADD COLUMN {column} TEXT NOT NULL DEFAULT ''");
                    foreach (var column in new[] { "FlatBonus", "TargetCount", "GoalPoints" })
                        if (!rewardColumns.Any(c => c.Name == column))
                            conn.Execute($"ALTER TABLE reward_rules ADD COLUMN {column} INTEGER NOT NULL DEFAULT 0");
                    conn.Execute("UPDATE reward_rules SET RuleType = 'per_unit' WHERE RuleType = ''");
                }
                conn.CreateTable<RewardRule>();
                conn.CreateTable<RewardRuleSet>();
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_reward_rule_sets_user_number ON reward_rule_sets (Username, Number)");
                var occurrenceColumns = conn.GetTableInfo("stat_occurrences");
                if (occurrenceColumns.Count > 0)
                {
                    if (!occurrenceColumns.Any(c => c.Name == nameof(StatOccurrence.SourceKind)))
                        conn.Execute("ALTER TABLE stat_occurrences ADD COLUMN SourceKind TEXT NOT NULL DEFAULT ''");
                    if (!occurrenceColumns.Any(c => c.Name == nameof(StatOccurrence.SourceId)))
                        conn.Execute("ALTER TABLE stat_occurrences ADD COLUMN SourceId INTEGER");
                    if (!occurrenceColumns.Any(c => c.Name == nameof(StatOccurrence.CallCategoryId)))
                        conn.Execute("ALTER TABLE stat_occurrences ADD COLUMN CallCategoryId INTEGER");
                    if (!occurrenceColumns.Any(c => c.Name == nameof(StatOccurrence.CallCategoryName)))
                        conn.Execute("ALTER TABLE stat_occurrences ADD COLUMN CallCategoryName TEXT");
                }
                conn.CreateTable<StatOccurrence>();
                conn.Execute("CREATE TABLE IF NOT EXISTS reward_stat_backfill_state (Id INTEGER PRIMARY KEY, CompletedAt TEXT NOT NULL)");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_stat_occurrences_legacy_event ON stat_occurrences (LegacyPointEventId) WHERE LegacyPointEventId IS NOT NULL");
                // Checklist item sources repeat on different dates. Replace the old
                // source-only key after restoring occurrences from the saved checks.
                string? sourceIndexSql = conn.ExecuteScalar<string?>(
                    "SELECT sql FROM sqlite_master WHERE type = 'index' AND name = 'IX_stat_occurrences_source'");
                if (sourceIndexSql != null && !sourceIndexSql.Contains("LocalDate", StringComparison.OrdinalIgnoreCase))
                    conn.Execute("DROP INDEX IX_stat_occurrences_source");
                bool repairedChecklistOccurrences = RepairChecklistItemOccurrences(conn);
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_stat_occurrences_source ON stat_occurrences (Username, SourceKind, SourceId, LocalDate) WHERE SourceKind <> '' AND SourceId IS NOT NULL");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_stat_occurrences_checklist_item_day ON stat_occurrences (Username, StatCode, LocalDate) WHERE StatCode GLOB 'checklist_item:*'");
                conn.Execute("CREATE INDEX IF NOT EXISTS IX_stat_occurrences_user_stat_date ON stat_occurrences (Username, StatCode, LocalDate)");
                conn.Execute("CREATE INDEX IF NOT EXISTS IX_reward_rules_user_order ON reward_rules (Username, SortOrder)");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_point_events_checklist_award ON point_events (RuleId, LocalDate) WHERE TriggerCode = 'checklist' AND RuleId IS NOT NULL");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_point_events_daily_rule_award ON point_events (RuleId, LocalDate) WHERE RuleType IN ('percent_of_stat', 'ratio', 'daily_goal') AND RuleId IS NOT NULL");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_point_events_daily_number_award ON point_events (RuleId, LocalDate) WHERE StatCode GLOB 'checklist_number:*' AND RuleId IS NOT NULL");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_point_events_sale_source ON point_events (RuleId, SourceKind, SourceId) WHERE SourceKind <> '' AND SourceId IS NOT NULL");
                int legacyUpdated = conn.Execute("UPDATE point_events SET StatCode = ActionCode, Units = 1, PointsPerUnit = Points, TriggerCode = 'live' WHERE RuleId IS NULL AND StatCode = ''");
                int legacyCalls = conn.Execute("INSERT OR IGNORE INTO stat_occurrences (Username, StatCode, ClientId, OccurredAt, LocalDate, LegacyPointEventId) SELECT Username, 'call_attempt', ClientId, OccurredAt, LocalDate, Id FROM point_events WHERE ActionCode = 'call_attempt' AND RuleId IS NULL");
                var toolbarColumns = conn.GetTableInfo("toolbar_items");
                bool addedHomeSortMode = false;
                if (toolbarColumns.Count > 0)
                {
                    if (!toolbarColumns.Any(c => c.Name == nameof(ToolbarItemSetting.IsVisibleOnHome)))
                        conn.Execute("ALTER TABLE toolbar_items ADD COLUMN IsVisibleOnHome INTEGER NOT NULL DEFAULT 0");
                    if (!toolbarColumns.Any(c => c.Name == nameof(ToolbarItemSetting.HomeSortOrder)))
                        conn.Execute("ALTER TABLE toolbar_items ADD COLUMN HomeSortOrder INTEGER NOT NULL DEFAULT 0");
                    if (!toolbarColumns.Any(c => c.Name == nameof(ToolbarItemSetting.HomeConfigured)))
                        conn.Execute("ALTER TABLE toolbar_items ADD COLUMN HomeConfigured INTEGER NOT NULL DEFAULT 0");
                    if (!toolbarColumns.Any(c => c.Name == nameof(ToolbarItemSetting.HomeSortMode)))
                    {
                        conn.Execute("ALTER TABLE toolbar_items ADD COLUMN HomeSortMode TEXT NOT NULL DEFAULT 'manual'");
                        addedHomeSortMode = true;
                    }
                    if (!toolbarColumns.Any(c => c.Name == nameof(ToolbarItemSetting.HomeSortAzMigrationApplied)))
                        conn.Execute("ALTER TABLE toolbar_items ADD COLUMN HomeSortAzMigrationApplied INTEGER NOT NULL DEFAULT 0");
                }
                conn.CreateTable<ToolbarItemSetting>();
                conn.CreateTable<HomeQuickAccessSetting>();
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_home_quick_access_user_code ON home_quick_access_settings (Username, ButtonCode)");
                var leadSettingsColumns = conn.GetTableInfo("lead_setup_settings");
                if (leadSettingsColumns.Count > 0 &&
                    !leadSettingsColumns.Any(column => column.Name ==
                        nameof(LeadSetupSettings.AskPointsWhenCreatingChecklistItems)))
                    conn.Execute("ALTER TABLE lead_setup_settings ADD COLUMN AskPointsWhenCreatingChecklistItems INTEGER NOT NULL DEFAULT 1");
                if (leadSettingsColumns.Count > 0 &&
                    !leadSettingsColumns.Any(column => column.Name ==
                        nameof(LeadSetupSettings.CalendarDefaultTab)))
                    conn.Execute("ALTER TABLE lead_setup_settings ADD COLUMN CalendarDefaultTab TEXT NOT NULL DEFAULT 'leads'");
                if (leadSettingsColumns.Count > 0 &&
                    !leadSettingsColumns.Any(column => column.Name ==
                        nameof(LeadSetupSettings.CalendarDayChipLimit)))
                    conn.Execute("ALTER TABLE lead_setup_settings ADD COLUMN CalendarDayChipLimit INTEGER NOT NULL DEFAULT 4");
                conn.CreateTable<LeadSetupSettings>();
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_toolbar_items_user_code ON toolbar_items (Username, DestinationCode)");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_scoring_versions_active_user ON scoring_versions (Username) WHERE IsActive = 1");
                conn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS IX_scoring_rules_version_action ON scoring_rules (VersionId, ActionCode)");
                conn.Execute("CREATE INDEX IF NOT EXISTS IX_point_events_user_date ON point_events (Username, LocalDate)");
                conn.CreateTable<Client>();
                conn.CreateTable<SalesGameInterview>();
                conn.CreateTable<SalesGamePoint>();
                conn.CreateTable<SalesGameExport>();
                conn.CreateTable<SalesGamePriority>();
                conn.CreateTable<SalesGameFocus>();
                conn.CreateTable<SalesGameRecommendationState>();
                bool migratedSales = SalesService.MigrateLegacy(conn);
                conn.Execute(
                    "UPDATE clients SET LastCalledDate = CreatedAt WHERE LastCalledDate IS NULL AND CreatedAt IS NOT NULL");
                SyncChangeTracker.Install(conn);
                if (legacyUpdated + legacyCalls > 0 || migratedSales || addedHomeSortMode || repairedChecklistOccurrences)
                    conn.Execute("UPDATE sync_change_marker SET ChangeCounter = ChangeCounter + 1 WHERE Id = 1");
            });
            try
            {
                await _db.RunInTransactionAsync(conn =>
                {
                    int completed = conn.ExecuteScalar<int>(
                        "SELECT COUNT(*) FROM reward_stat_backfill_state WHERE Id = 1");
                    if (completed > 0) return;
                    BackfillRewardStatOccurrences(conn);
                    conn.Execute("INSERT INTO reward_stat_backfill_state (Id, CompletedAt) VALUES (1, ?)",
                        DateTime.UtcNow);
                });
            }
            catch (Exception backfillException)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[Database.RewardStatBackfill] specter_clients.db: " +
                    $"{backfillException.GetType().FullName}: {backfillException.Message}");
            }
            try
            {
                await _db.RunInTransactionAsync(conn =>
                {
                    conn.Execute("CREATE TABLE IF NOT EXISTS sale_stat_backfill_state (Id INTEGER PRIMARY KEY, CompletedAt TEXT NOT NULL)");
                    if (conn.ExecuteScalar<int>("SELECT COUNT(*) FROM sale_stat_backfill_state WHERE Id = 1") > 0) return;
                    foreach (var sale in conn.Table<Sale>().ToList())
                    {
                        var typeIds = conn.Table<SaleTypeLink>().Where(x => x.SaleId == sale.Id)
                            .ToList().Select(x => x.TypeId).ToArray();
                        PointsService.BackfillSaleOccurrences(conn, sale, typeIds);
                    }
                    conn.Execute("INSERT INTO sale_stat_backfill_state (Id, CompletedAt) VALUES (1, ?)", DateTime.UtcNow);
                });
            }
            catch (Exception backfillException)
            {
                System.Diagnostics.Debug.WriteLine($"[Database.SaleStatBackfill] {backfillException}");
            }
            LeadLabelService.SetCache(await _db.Table<LeadColorLabel>().ToListAsync());
            _isInitialized = true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[Database.Initialize] specter_clients.db: " +
                $"{exception.GetType().FullName}: {exception.Message}");
            if (_db != null)
            {
                try { await _db.CloseAsync(); }
                catch (Exception closeException)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[Database.Initialize.Close] specter_clients.db: " +
                        $"{closeException.GetType().FullName}: {closeException.Message}");
                }
            }
            _db = null;
            _isInitialized = false;
            if (exception is DatabaseAccessException)
                throw;
            throw new DatabaseAccessException(exception.Message, exception);
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task BackupToAsync(string destinationPath)
    {
        var connection = (SQLiteAsyncConnection)await GetConnectionAsync();
        await EncryptedDatabaseBackup.CreateAsync(
            connection,
            destinationPath,
            _dbPassword ?? throw new InvalidOperationException("Client database password not set."));
    }

    private bool RepairChecklistItemOccurrences(SQLiteConnection database)
    {
        database.Execute("CREATE TABLE IF NOT EXISTS checklist_item_occurrence_migration (Id INTEGER PRIMARY KEY, CompletedAt TEXT NOT NULL)");
        if (database.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM checklist_item_occurrence_migration WHERE Id = 1") != 0)
            return false;

        var items = database.Table<ShiftChecklistItem>().ToList()
            .ToDictionary(item => item.Id);
        var expected = new HashSet<(string Username, int ItemId, string Date)>();
        foreach (var check in database.Table<ShiftChecklistCheck>().ToList())
            if (items.TryGetValue(check.ChecklistItemId, out var item) &&
                item.Username == check.Username)
                expected.Add((check.Username, check.ChecklistItemId, check.LocalDate));
        foreach (var number in database.Table<ShiftChecklistNumber>().ToList())
            if (items.TryGetValue(number.ChecklistItemId, out var item) &&
                item.Username == number.Username)
                expected.Add((number.Username, number.ChecklistItemId, number.LocalDate));

        var existing = database.Table<StatOccurrence>().ToList()
            .Where(row => RewardStatCodes.TryGetChecklistItemId(row.StatCode, out _))
            .GroupBy(row =>
            {
                RewardStatCodes.TryGetChecklistItemId(row.StatCode, out int itemId);
                return (row.Username, ItemId: itemId, Date: row.LocalDate);
            })
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Id).ToList());
        var changed = new HashSet<(string Username, int ItemId, string Date)>();
        foreach (var (key, rows) in existing)
        {
            if (!expected.Contains(key))
            {
                foreach (var row in rows) database.Delete(row);
                changed.Add(key);
                continue;
            }
            foreach (var duplicate in rows.Skip(1))
            {
                database.Delete(duplicate);
                changed.Add(key);
            }
            var kept = rows[0];
            string code = RewardStatCodes.ForChecklistItem(key.ItemId);
            if (kept.SourceKind != code || kept.SourceId != key.ItemId)
            {
                kept.SourceKind = code;
                kept.SourceId = key.ItemId;
                database.Update(kept);
            }
        }
        foreach (var key in expected.Except(existing.Keys))
        {
            string code = RewardStatCodes.ForChecklistItem(key.ItemId);
            database.Insert(new StatOccurrence
            {
                Username = key.Username, StatCode = code, LocalDate = key.Date,
                SourceKind = code, SourceId = key.ItemId
            });
            changed.Add(key);
        }
        foreach (var key in changed)
            _points.RefreshChecklistItemAwards(database, key.Username, key.ItemId, key.Date);
        database.Execute("INSERT INTO checklist_item_occurrence_migration (Id, CompletedAt) VALUES (1, ?)",
            DateTime.UtcNow);
        return changed.Count > 0;
    }

    private static int BackfillRewardStatOccurrences(SQLiteConnection database)
    {
        var candidates = new List<StatOccurrence>();
        void Add(string username, string statCode, int? clientId, DateTime? occurredAt,
            string sourceKind, int sourceId, string? date = null)
        {
            candidates.Add(new StatOccurrence
            {
                Username = username, StatCode = statCode, ClientId = clientId,
                OccurredAt = occurredAt,
                LocalDate = date ?? PointsService.LocalDateCode(occurredAt!.Value),
                SourceKind = sourceKind, SourceId = sourceId
            });
        }

        foreach (var client in database.Table<Client>().ToList())
        {
            Add(client.Username, RewardStatCodes.LeadAdded, client.Id,
                client.CreatedAt, "client_created", client.Id);
            if (client.IsArchived)
                Add(client.Username, RewardStatCodes.ForArchiveOutcome(client.ArchiveOutcome),
                    client.Id, client.ArchivedAt, "client_archived", client.Id,
                    client.ArchivedAt.HasValue ? null : "");
        }
        var calls = database.Table<ObjectionCall>().ToList()
            .ToDictionary(call => call.Id);
        foreach (var call in calls.Values)
            Add(call.Username, RewardStatCodes.ObjectionCall, call.ClientId,
                call.LoggedAt, "objection_call", call.Id);
        foreach (var objectionEvent in database.Table<ObjectionEvent>().ToList())
        {
            if (!calls.TryGetValue(objectionEvent.CallId, out var call) ||
                call.Username != objectionEvent.Username) continue;
            Add(call.Username, RewardStatCodes.ObjectionLogged, call.ClientId,
                call.LoggedAt, "objection_logged", objectionEvent.Id);
            string statCode = objectionEvent.Outcome switch
            {
                ObjectionOutcomes.Passed => RewardStatCodes.ResponseWorked,
                ObjectionOutcomes.Lost => RewardStatCodes.ResponseDidNotWork,
                _ => ""
            };
            Add(call.Username, statCode, call.ClientId, call.LoggedAt,
                "objection_response", objectionEvent.Id);
        }
        foreach (var completion in database.Table<ShiftChecklistCompletion>().ToList())
            Add(completion.Username, RewardStatCodes.ForChecklistSection(completion.Section),
                null, null, "checklist_completion", completion.Id,
                completion.LocalDate);
        int count = 0;
        foreach (var group in candidates.GroupBy(item =>
            (item.Username, item.StatCode, item.LocalDate)))
        {
            int existing = database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                group.Key.Username, group.Key.StatCode, group.Key.LocalDate);
            int needed = Math.Max(0, group.Count() - existing);
            foreach (var candidate in group.Take(needed))
                count += database.Insert(candidate, "OR IGNORE");
        }
        return count;
    }

    internal static async Task VerifySnapshotSchemaAsync(SQLiteAsyncConnection connection)
    {
        Type[] models =
        [
            typeof(Client), typeof(ClientCategory), typeof(Lookout),
            typeof(StylePreset), typeof(LeadColorLabel), typeof(ShiftChecklistItem),
            typeof(ShiftChecklistCheck), typeof(ShiftChecklistNumber),
            typeof(ShiftChecklistCompletion),
            typeof(ShiftChecklistSectionStyle), typeof(Objection),
            typeof(ObjectionCall), typeof(ObjectionResponse), typeof(ObjectionEvent),
            typeof(ScoringVersion), typeof(ScoringRule), typeof(PointEvent),
            typeof(RewardRule), typeof(RewardRuleSet), typeof(StatOccurrence),
            typeof(ToolbarItemSetting), typeof(HomeQuickAccessSetting),
            typeof(SalesGameInterview), typeof(SalesGamePoint),
            typeof(SalesGameExport), typeof(SalesGamePriority), typeof(SalesGameFocus),
            typeof(SalesGameRecommendationState)
        ];
        foreach (Type model in models)
        {
            var mapping = await connection.GetMappingAsync(model);
            var columns = await connection.GetTableInfoAsync(mapping.TableName);
            var names = columns.Select(column => column.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (columns.Count == 0 || mapping.Columns.Any(column => !names.Contains(column.Name)))
            {
                throw new InvalidOperationException(AppStrings.FreshSyncNeeded);
            }
        }
    }

    private static void MigrateObjectionResponses(SQLiteConnection conn)
    {
        var responses = conn.Table<ObjectionResponse>().ToList();
        var events = conn.Table<ObjectionEvent>()
            .Where(objectionEvent => objectionEvent.ResponseId == null)
            .ToList()
            .Where(objectionEvent => !string.IsNullOrWhiteSpace(objectionEvent.Words));

        foreach (var objectionEvent in events)
        {
            string text = objectionEvent.Words.Trim();
            var response = responses.FirstOrDefault(candidate =>
                candidate.Username == objectionEvent.Username &&
                candidate.ObjectionId == objectionEvent.ObjectionId &&
                ObjectionSearch.IsExactMatch(candidate.Text, text));
            if (response == null)
            {
                response = new ObjectionResponse
                {
                    Username = objectionEvent.Username,
                    ObjectionId = objectionEvent.ObjectionId,
                    Text = text,
                    CreatedAt = DateTime.UtcNow
                };
                conn.Insert(response);
                responses.Add(response);
            }

            objectionEvent.ResponseId = response.Id;
            conn.Update(objectionEvent);
        }
    }

    public async Task<List<ToolbarItemSetting>> GetOrCreateToolbarItemsAsync(
        string username,
        IReadOnlyList<ToolbarItemSetting> initialItems,
        IReadOnlyList<ToolbarItemSetting> availableItems)
    {
        var connection = await GetConnectionAsync();
        List<ToolbarItemSetting> result = [];
        await connection.RunInTransactionAsync(database =>
        {
            var rows = database.Table<ToolbarItemSetting>()
                .Where(item => item.Username == username).ToList();
            var defaults = availableItems.ToDictionary(item => item.DestinationCode, StringComparer.Ordinal);
            foreach (var row in rows.Where(row => !row.HomeConfigured))
            {
                if (defaults.TryGetValue(row.DestinationCode, out var fallback))
                {
                    row.IsVisibleOnHome = fallback.IsVisibleOnHome;
                    row.HomeSortOrder = fallback.HomeSortOrder;
                }
                row.HomeConfigured = true;
                database.Update(row);
            }
            var home = rows.FirstOrDefault(row => row.DestinationCode == AppToolbarConfiguration.HomeCode);
            if (home != null && !home.HomeSortAzMigrationApplied && !_uploadLock.IsLocked)
            {
                if (home.HomeSortMode == HomeSortModes.Manual)
                    home.HomeSortMode = HomeSortModes.Az;
                home.HomeSortAzMigrationApplied = true;
                database.Update(home);
            }
            if (rows.Count == 0 && !_uploadLock.IsLocked)
            {
                foreach (var item in initialItems)
                {
                    item.Username = username;
                    database.Insert(item);
                    rows.Add(item);
                }
            }
            int nextOrder = rows.Count == 0 ? 0 : rows.Max(item => item.SortOrder) + 1;
            var seen = rows.Select(item => item.DestinationCode)
                .ToHashSet(StringComparer.Ordinal);
            if (!_uploadLock.IsLocked)
            {
                foreach (var item in availableItems)
                {
                    if (!seen.Add(item.DestinationCode)) continue;
                    item.Username = username;
                    item.SortOrder = item.DestinationCode == AppToolbarConfiguration.HomeCode
                        ? -1 : nextOrder++;
                    database.Insert(item);
                    rows.Add(item);
                }
            }
            result = rows.OrderBy(item => item.SortOrder).ThenBy(item => item.Id).ToList();
        });
        return result;
    }

    public async Task SaveToolbarItemsAsync(string username,
        IReadOnlyList<ToolbarItemSetting> items)
    {
        var connection = await GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            var existing = database.Table<ToolbarItemSetting>()
                .Where(row => row.Username == username).ToList()
                .ToDictionary(row => row.DestinationCode, StringComparer.Ordinal);
            foreach (var item in items)
            {
                item.Username = username;
                if (existing.TryGetValue(item.DestinationCode, out var row))
                {
                    item.Id = row.Id;
                    database.Update(item);
                }
                else database.Insert(item);
            }
            HomeQuickAccessService.RemoveHiddenPins(database, username);
        });
    }

    public async Task<List<ClientCategory>> GetCategoriesAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<ClientCategory>()
            .Where(c => c.Username == username)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<ClientCategory> AddCategoryAsync(string username, string name)
    {
        var conn = await GetConnectionAsync();
        var cat = new ClientCategory { Username = username, Name = name };
        await conn.InsertAsync(cat);
        return cat;
    }

    public async Task RenameCategoryAsync(int id, string username, string name)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE client_categories SET Name = ? WHERE Id = ? AND Username = ?",
            name, id, username);
    }

    public async Task<CategoryUsageCounts> GetCategoryUsageCountsAsync(
        int id,
        string username)
    {
        var conn = await GetConnectionAsync();
        int leadCount = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM clients WHERE CategoryId = ? AND Username = ?",
            id, username);
        int objectionCallCount = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM objection_calls WHERE CategoryId = ? AND Username = ?",
            id, username);
        return new CategoryUsageCounts(leadCount, objectionCallCount);
    }

    public async Task DeleteCategoryAsync(int id, string username)
    {
        var conn = await GetConnectionAsync();
        await conn.RunInTransactionAsync(database =>
        {
            int ownedCategoryCount = database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM client_categories WHERE Id = ? AND Username = ?",
                id, username);
            if (ownedCategoryCount == 0) return;

            database.Execute(
                "UPDATE clients SET CategoryId = NULL, UpdatedAt = ? WHERE CategoryId = ? AND Username = ?",
                DateTime.UtcNow, id, username);
            database.Execute(
                "UPDATE objection_calls SET CategoryId = NULL WHERE CategoryId = ? AND Username = ?",
                id, username);
            database.Execute(
                "DELETE FROM client_categories WHERE Id = ? AND Username = ?",
                id, username);
        });
    }

    public async Task<ClientCategory?> GetCategoryAsync(int id)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<ClientCategory>().Where(c => c.Id == id).FirstOrDefaultAsync();
    }

    public async Task<List<Client>> GetClientsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Client>()
            .Where(c => c.Username == username &&
                        !c.IsArchived &&
                        !c.IsExpired &&
                        c.LookoutId == null)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Client>> GetActiveClientsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Client>()
            .Where(c => c.Username == username &&
                        !c.IsArchived &&
                        !c.IsExpired &&
                        c.LookoutId == null)
            .ToListAsync();
    }

    public async Task<List<Client>> GetMustCallClientsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        var clients = await conn.Table<Client>()
            .Where(c => c.Username == username && c.IsMustCall && !c.IsArchived && !c.IsExpired)
            .ToListAsync();
        return MustCallLeadOrder.Sort(clients);
    }

    public async Task<int> GetExpiredMustCallCountAsync(string username, int? labelFilter = null)
    {
        var conn = await GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM clients WHERE Username = ? AND IsMustCall = 1 AND IsExpired = 1 " +
            "AND IsArchived = 0 AND (? IS NULL OR (? = 0 AND LabelId IS NULL) OR LabelId = ?)",
            username, labelFilter, labelFilter, labelFilter);
    }

    public async Task<int> SetMustCallAsync(string username, IEnumerable<int> ids, bool enabled)
    {
        var conn = await GetConnectionAsync();
        int changed = 0;
        DateTime now = DateTime.UtcNow;
        await conn.RunInTransactionAsync(db =>
        {
            foreach (int id in ids.Distinct())
                changed += db.Execute(
                    "UPDATE clients SET IsMustCall = ?, MustCallSetAt = ?, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0 AND IsMustCall != ?",
                    enabled, enabled ? now : null, now, id, username, enabled);
        });
        return changed;
    }

    public async Task<List<Client>> GetDueClientsAsync(
        string username,
        DateTime? today = null)
    {
        DateTime dueThrough = (today ?? DateTime.Today).Date;
        var active = await GetActiveClientsAsync(username);
        return active
            .Where(client => client.ScheduledDate.HasValue &&
                client.ScheduledDate.Value.Date <= dueThrough)
            .OrderByDescending(client => client.ClosingChance)
            .ThenBy(client => client.ScheduledDate)
            .ThenBy(client => client.Id)
            .ToList();
    }

    public static LeadAging GetLeadAging(
        Client client,
        DateTime? localToday = null,
        DateTime? resetAtUtc = null)
    {
        DateTime? lastDate = client.LastCalledDate;
        if (resetAtUtc.HasValue && (!lastDate.HasValue || resetAtUtc.Value > lastDate.Value))
            lastDate = resetAtUtc;
        if (!lastDate.HasValue)
            return new LeadAging(null, LeadAgingBucket.SevenOrMoreDays);

        int days = GetLocalCalendarDaysSince(lastDate.Value, localToday);
        LeadAgingBucket bucket = days switch
        {
            0 => LeadAgingBucket.Today,
            1 => LeadAgingBucket.OneDay,
            <= 3 => LeadAgingBucket.TwoToThreeDays,
            <= 6 => LeadAgingBucket.FourToSixDays,
            _ => LeadAgingBucket.SevenOrMoreDays
        };
        return new LeadAging(days, bucket);
    }

    public static int GetLocalCalendarDaysSince(
        DateTime storedUtcDate,
        DateTime? localToday = null)
    {
        DateTime dateUtc = storedUtcDate.Kind switch
        {
            DateTimeKind.Utc => storedUtcDate,
            DateTimeKind.Local => storedUtcDate.ToUniversalTime(),
            _ => DateTime.SpecifyKind(storedUtcDate, DateTimeKind.Utc)
        };
        DateTime today = (localToday ?? DateTime.Today).Date;
        return Math.Max(0, (today - dateUtc.ToLocalTime().Date).Days);
    }

    public async Task<List<Client>> GetActiveScheduledClientsAsync(
        string username,
        DateTime firstDate,
        DateTime lastDate)
    {
        var conn = await GetConnectionAsync();
        var scheduled = await conn.Table<Client>()
            .Where(c => c.Username == username &&
                        !c.IsArchived &&
                        !c.IsExpired &&
                        c.LookoutId == null &&
                        c.ScheduledDate != null)
            .ToListAsync();

        return scheduled
            .Where(c => c.ScheduledDate!.Value.Date >= firstDate.Date &&
                        c.ScheduledDate.Value.Date <= lastDate.Date)
            .ToList();
    }

    public async Task<List<Client>> GetArchivedClientsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Client>()
            .Where(c => c.Username == username && c.IsArchived)
            .OrderByDescending(c => c.ArchivedAt)
            .ToListAsync();
    }

    public async Task<List<Client>> GetExpiredClientsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Client>()
            .Where(c => c.Username == username &&
                        !c.IsArchived &&
                        c.IsExpired &&
                        c.LookoutId == null)
            .OrderByDescending(c => c.ExpiredAt)
            .ToListAsync();
    }

    public async Task<int> ExpireOverdueLeadsAsync(
        string username,
        DateTime? today = null)
    {
        if (_uploadLock.IsLocked) return 0;
        var preference = CalendarLeadExpiryService.GetPreference();
        if (!preference.ExpireOverdueLeads)
            return 0;

        var conn = await GetConnectionAsync();
        var candidates = await conn.Table<Client>()
            .Where(c => c.Username == username &&
                        !c.IsArchived &&
                        !c.IsExpired && !c.IsMustCall &&
                        c.LookoutId == null &&
                        c.ScheduledDate != null)
            .ToListAsync();
        var toExpire = candidates
            .Where(c => CalendarLeadExpiryService.IsPastCutoff(
                c.ScheduledDate!.Value, preference, today))
            .ToList();
        if (toExpire.Count == 0)
            return 0;

        if (_uploadLock.IsLocked) return 0;

        DateTime expiredAt = DateTime.UtcNow;
        int expired = 0;
        await conn.RunInTransactionAsync(db =>
        {
            foreach (var client in toExpire)
            {
                expired += db.Execute("UPDATE clients SET IsExpired = 1, ExpiredAt = ?, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0 AND IsExpired = 0 AND IsMustCall = 0",
                    expiredAt, expiredAt, client.Id, username);
            }
        });
        return expired;
    }

    public async Task<(int ActiveCount, int WouldArchive)> GetAutoArchiveApplyCountsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        var active = await conn.Table<Client>()
            .Where(c => c.Username == username && !c.IsArchived && !c.IsExpired && c.LookoutId == null)
            .ToListAsync();
        var preference = LeadAutoArchiveService.GetPreference();
        int due = active.Count(client =>
            LeadAutoArchiveService.GetStatus(client, preference, assumeEnabled: true).IsDue);
        return (active.Count, due);
    }

    public async Task<int> EnableAutoArchiveForAllActiveAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.ExecuteAsync(
            "UPDATE clients SET AutoArchiveEnabled = 1, UpdatedAt = ? WHERE Username = ? AND IsArchived = 0 AND IsExpired = 0 AND LookoutId IS NULL",
            DateTime.UtcNow, username);
    }

    public async Task<List<Client>> GetAutoArchiveDueLeadsAsync(
        string username, DateTime? localToday = null)
    {
        var conn = await GetConnectionAsync();
        var preference = LeadAutoArchiveService.GetPreference();
        DateTime today = (localToday ?? DateTime.Today).Date;
        var candidates = await conn.Table<Client>()
            .Where(c => c.Username == username && !c.IsArchived &&
                c.LookoutId == null && c.AutoArchiveEnabled)
            .ToListAsync();
        return candidates.Where(c => LeadAutoArchiveService.GetStatus(c, preference, today).IsDue)
            .OrderBy(c => c.ScheduledDate).ThenBy(c => c.Name).ToList();
    }

    public async Task<int> KeepAutoArchiveLeadsAsync(string username, IEnumerable<int> clientIds)
    {
        int[] ids = clientIds.Distinct().ToArray();
        if (ids.Length == 0) return 0;
        var conn = await GetConnectionAsync();
        var preference = LeadAutoArchiveService.GetPreference();
        DateTime today = DateTime.Today;
        DateTime now = DateTime.UtcNow;
        int kept = 0;
        await conn.RunInTransactionAsync(database =>
        {
            var candidates = database.Table<Client>()
                .Where(c => c.Username == username && !c.IsArchived &&
                    c.LookoutId == null && c.AutoArchiveEnabled).ToList();
            foreach (var client in candidates.Where(c => ids.Contains(c.Id) &&
                LeadAutoArchiveService.GetStatus(c, preference, today).IsDue))
                kept += database.Execute(
                    "UPDATE clients SET AutoArchiveResetAt = ?, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0",
                    now, now, client.Id, username);
        });
        return kept;
    }

    public async Task<int> ArchiveReviewedAutoArchiveLeadsAsync(
        string username, IEnumerable<int> clientIds)
    {
        int[] ids = clientIds.Distinct().ToArray();
        if (ids.Length == 0) return 0;
        var conn = await GetConnectionAsync();
        var preference = LeadAutoArchiveService.GetPreference();
        DateTime today = DateTime.Today;
        DateTime now = DateTime.UtcNow;
        int archived = 0;
        await conn.RunInTransactionAsync(database =>
        {
            var candidates = database.Table<Client>()
                .Where(c => c.Username == username && !c.IsArchived &&
                    c.LookoutId == null && c.AutoArchiveEnabled).ToList();
            foreach (var client in candidates.Where(c => ids.Contains(c.Id) &&
                LeadAutoArchiveService.GetStatus(c, preference, today).IsDue))
            {
                ApplyArchiveChange(database,
                    new ArchiveLeadChange(client, false, ArchiveOutcomeValues.AutoNoContact, ""), now);
                archived++;
            }
        });
        if (archived > 0) _points.NotifyPointsChanged(username);
        return archived;
    }

    public async Task ArchiveClientAsync(int id, string username, string outcome)
    {
        var conn = await GetConnectionAsync();
        var client = await conn.Table<Client>()
            .Where(c => c.Id == id && c.Username == username)
            .FirstOrDefaultAsync();
        if (client == null) return;
        await ArchiveLeadsAsync(
        [
            new ArchiveLeadChange(
                client,
                false,
                AppStrings.GetArchiveOutcomeValue(outcome),
                client.SaleConducs)
        ]);
    }

    public async Task ArchiveLeadsAsync(IReadOnlyList<ArchiveLeadChange> changes)
    {
        if (changes.Count == 0) return;

        var conn = await GetConnectionAsync();
        DateTime changedAt = DateTime.UtcNow;
        await conn.RunInTransactionAsync(database =>
        {
            foreach (var change in changes)
                ApplyArchiveChange(database, change, changedAt);
        });

        foreach (string username in changes
            .Select(change => change.Client.Username)
            .Distinct(StringComparer.Ordinal))
        {
            _points.NotifyPointsChanged(username);
        }

        foreach (var change in changes)
        {
            if (change.Called)
            {
                change.Client.CallAttemptCount++;
                change.Client.LastCalledDate = changedAt;
            }
            change.Client.IsArchived = true;
            change.Client.ArchivedAt = changedAt;
            change.Client.IsExpired = false;
            change.Client.ExpiredAt = null;
            change.Client.LookoutId = null;
            change.Client.LookoutAddedAt = null;
            change.Client.LookoutNote = "";
            change.Client.ScheduledDate = null;
            change.Client.ArchiveOutcome = change.Outcome;
            change.Client.SaleConducs = change.Outcome == ArchiveOutcomeValues.Sold
                ? change.Conducts.Trim()
                : "";
            change.Client.UpdatedAt = changedAt;
        }
    }

    private void ApplyArchiveChange(SQLiteConnection database, ArchiveLeadChange change, DateTime changedAt)
    {
        if (change.Called)
        {
            LogCallAttempt(database, change.Client.Id, change.Client.Username, changedAt);
            _points.RecordAction(database, change.Client.Username,
                PointActionCodes.CallAttempt, change.Client.Id, changedAt);
        }
        int updated = database.Execute(
            "UPDATE clients SET IsArchived = 1, ArchivedAt = ?, IsExpired = 0, ExpiredAt = NULL, IsMustCall = 0, MustCallSetAt = NULL, LookoutId = NULL, LookoutAddedAt = NULL, LookoutNote = '', ScheduledDate = NULL, ArchiveOutcome = ?, SaleConducs = ?, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0",
            changedAt, change.Outcome,
            change.Outcome == ArchiveOutcomeValues.Sold ? change.Conducts.Trim() : "",
            changedAt, change.Client.Id, change.Client.Username);
        if (updated != 1)
            throw new InvalidOperationException("The client no longer exists or is archived.");
        if (change.Outcome == ArchiveOutcomeValues.Sold)
            SalesService.AddArchivedSale(database, change.Client, changedAt,
                change.SaleTypeIds, change.SaleConductIds, _points);
        string statCode = RewardStatCodes.ForArchiveOutcome(change.Outcome);
        _points.RecordStat(database, change.Client.Username, statCode,
            change.Client.Id, changedAt);
    }

    public async Task PostponeLeadsAsync(IReadOnlyList<PostponeLeadChange> changes)
    {
        if (changes.Count == 0) return;

        var conn = await GetConnectionAsync();
        DateTime changedAt = DateTime.UtcNow;
        await conn.RunInTransactionAsync(database =>
        {
            foreach (var change in changes)
            {
                if (change.Called)
                {
                    LogCallAttempt(database, change.Client.Id, change.Client.Username, changedAt);
                    _points.RecordAction(
                        database,
                        change.Client.Username,
                        PointActionCodes.CallAttempt,
                        change.Client.Id,
                        changedAt);
                }

                int updated = database.Execute(
                    "UPDATE clients SET ScheduledDate = ?, IsExpired = 0, ExpiredAt = NULL, LookoutId = NULL, LookoutAddedAt = NULL, LookoutNote = '', UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0",
                    change.ScheduledDate.Date,
                    changedAt,
                    change.Client.Id,
                    change.Client.Username);
                if (updated != 1)
                    throw new InvalidOperationException("The client no longer exists or is archived.");
            }
        });

        foreach (string username in changes.Where(change => change.Called)
            .Select(change => change.Client.Username)
            .Distinct(StringComparer.Ordinal))
        {
            _points.NotifyPointsChanged(username);
        }

        foreach (var change in changes)
        {
            if (change.Called)
            {
                change.Client.CallAttemptCount++;
                change.Client.LastCalledDate = changedAt;
            }
            change.Client.ScheduledDate = change.ScheduledDate.Date;
            change.Client.IsExpired = false;
            change.Client.ExpiredAt = null;
            change.Client.LookoutId = null;
            change.Client.LookoutAddedAt = null;
            change.Client.LookoutNote = "";
            change.Client.UpdatedAt = changedAt;
        }
    }

    public async Task RestoreClientAsync(int id, string username, DateTime scheduledDate)
    {
        var conn = await GetConnectionAsync();
        DateTime restoredAt = DateTime.UtcNow;
        await conn.ExecuteAsync(
            "UPDATE clients SET IsArchived = 0, ArchivedAt = NULL, IsExpired = 0, ExpiredAt = NULL, IsMustCall = 0, MustCallSetAt = NULL, LookoutId = NULL, LookoutAddedAt = NULL, LookoutNote = '', ArchiveOutcome = '', ScheduledDate = ?, SaleConducs = '', AutoArchiveResetAt = ?, UpdatedAt = ? WHERE Id = ? AND Username = ?",
            scheduledDate.Date, restoredAt, restoredAt, id, username);
    }

    public async Task RestoreExpiredClientAsync(
        int id,
        string username,
        DateTime scheduledDate)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE clients SET IsExpired = 0, ExpiredAt = NULL, LookoutId = NULL, LookoutAddedAt = NULL, LookoutNote = '', ScheduledDate = ?, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0",
            scheduledDate.Date, DateTime.UtcNow, id, username);
    }

    public async Task<List<Lookout>> GetLookoutsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        var lookouts = await conn.Table<Lookout>()
            .Where(lookout => lookout.Username == username)
            .ToListAsync();
        return lookouts
            .OrderBy(lookout => lookout.SortOrder)
            .ThenBy(lookout => lookout.Id)
            .ToList();
    }

    public async Task<List<LookoutSummary>> GetLookoutSummariesAsync(string username)
    {
        var lookouts = await GetLookoutsAsync(username);
        var conn = await GetConnectionAsync();
        var parkedClients = await conn.Table<Client>()
            .Where(client =>
                client.Username == username &&
                !client.IsArchived &&
                client.LookoutId != null)
            .ToListAsync();
        return lookouts
            .Select(lookout => new LookoutSummary(
                lookout,
                parkedClients.Count(client => client.LookoutId == lookout.Id)))
            .ToList();
    }

    public async Task<Lookout> AddLookoutAsync(
        string username,
        string name,
        string description)
    {
        var conn = await GetConnectionAsync();
        var existing = await conn.Table<Lookout>()
            .Where(lookout => lookout.Username == username)
            .ToListAsync();
        var lookout = new Lookout
        {
            Username = username,
            Name = name,
            Description = description,
            SortOrder = existing.Count == 0
                ? 0
                : existing.Max(candidate => candidate.SortOrder) + 1,
            CreatedAt = DateTime.UtcNow
        };
        await conn.InsertAsync(lookout);
        return lookout;
    }

    public async Task UpdateLookoutAsync(
        int lookoutId,
        string username,
        string name,
        string description)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE lookouts SET Name = ?, Description = ? WHERE Id = ? AND Username = ?",
            name, description, lookoutId, username);
    }

    public async Task MoveLookoutAsync(
        int lookoutId,
        string username,
        int direction)
    {
        var conn = await GetConnectionAsync();
        var lookouts = (await GetLookoutsAsync(username)).ToList();
        int index = lookouts.FindIndex(lookout => lookout.Id == lookoutId);
        int targetIndex = index + direction;
        if (index < 0 || targetIndex < 0 || targetIndex >= lookouts.Count)
            return;

        var lookout = lookouts[index];
        var target = lookouts[targetIndex];
        int order = lookout.SortOrder;
        lookout.SortOrder = target.SortOrder;
        target.SortOrder = order;
        if (lookout.SortOrder == target.SortOrder)
        {
            lookout.SortOrder = targetIndex;
            target.SortOrder = index;
        }
        await conn.RunInTransactionAsync(database =>
        {
            database.Update(lookout);
            database.Update(target);
        });
    }

    public async Task<List<Client>> GetLookoutClientsAsync(
        int lookoutId,
        string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Client>()
            .Where(client =>
                client.Username == username &&
                !client.IsArchived &&
                client.LookoutId == lookoutId)
            .OrderBy(client => client.LookoutAddedAt)
            .ToListAsync();
    }

    public async Task<List<Client>> GetLookoutPickerClientsAsync(
        int lookoutId,
        string username)
    {
        var conn = await GetConnectionAsync();
        var clients = await conn.Table<Client>()
            .Where(client =>
                client.Username == username &&
                !client.IsArchived)
            .ToListAsync();
        return clients
            .Where(client => client.LookoutId != lookoutId)
            .OrderBy(client => client.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(client => client.Id)
            .ToList();
    }

    public async Task<bool> PutClientInLookoutAsync(
        int clientId,
        string username,
        int lookoutId,
        string note)
    {
        int changed = await PutClientsInLookoutAsync(
            [clientId], username, lookoutId, note);
        return changed == 1;
    }

    public async Task<int> PutClientsInLookoutAsync(
        IEnumerable<int> clientIds,
        string username,
        int lookoutId,
        string note)
    {
        var distinctClientIds = clientIds.Distinct().ToList();
        if (distinctClientIds.Count == 0) return 0;

        var conn = await GetConnectionAsync();
        int changed = 0;
        DateTime changedAt = DateTime.UtcNow;
        await conn.RunInTransactionAsync(database =>
        {
            int lookoutCount = database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM lookouts WHERE Id = ? AND Username = ?",
                lookoutId, username);
            if (lookoutCount == 0) return;

            foreach (int clientId in distinctClientIds)
            {
                changed += database.Execute(
                    "UPDATE clients SET LookoutId = ?, LookoutAddedAt = ?, LookoutNote = ?, ScheduledDate = NULL, IsExpired = 0, ExpiredAt = NULL, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0",
                    lookoutId, changedAt, note, changedAt, clientId, username);
            }
        });
        return changed;
    }

    public async Task RemoveClientFromLookoutAsync(
        int clientId,
        string username,
        DateTime? scheduledDate = null)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE clients SET LookoutId = NULL, LookoutAddedAt = NULL, LookoutNote = '', ScheduledDate = ?, IsExpired = 0, ExpiredAt = NULL, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 0",
            scheduledDate?.Date, DateTime.UtcNow, clientId, username);
    }

    public async Task<int> TriggerLookoutAsync(
        int lookoutId,
        string username,
        DateTime scheduledDate)
    {
        var conn = await GetConnectionAsync();
        return await conn.ExecuteAsync(
            "UPDATE clients SET LookoutId = NULL, LookoutAddedAt = NULL, LookoutNote = '', ScheduledDate = ?, IsExpired = 0, ExpiredAt = NULL, UpdatedAt = ? WHERE LookoutId = ? AND Username = ? AND IsArchived = 0",
            scheduledDate.Date, DateTime.UtcNow, lookoutId, username);
    }

    public async Task<int> DeleteLookoutAsync(int lookoutId, string username)
    {
        var conn = await GetConnectionAsync();
        int restoredCount = 0;
        await conn.RunInTransactionAsync(database =>
        {
            restoredCount = database.Execute(
                "UPDATE clients SET LookoutId = NULL, LookoutAddedAt = NULL, LookoutNote = '', ScheduledDate = NULL, IsExpired = 0, ExpiredAt = NULL, UpdatedAt = ? WHERE LookoutId = ? AND Username = ? AND IsArchived = 0",
                DateTime.UtcNow, lookoutId, username);
            database.Execute(
                "DELETE FROM lookouts WHERE Id = ? AND Username = ?",
                lookoutId, username);
        });
        return restoredCount;
    }

    public async Task UpdateSaleConductsAsync(int id, string username, string conducts)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE clients SET SaleConducs = ? WHERE Id = ? AND Username = ?",
            conducts, id, username);
    }

    public async Task<Client?> GetClientAsync(int id)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Client>()
            .Where(c => c.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<List<ShiftChecklistItem>> GetShiftChecklistItemsAsync(
        string username)
    {
        var conn = await GetConnectionAsync();
        var items = await conn.Table<ShiftChecklistItem>()
            .Where(item => item.Username == username && !item.IsDeleted)
            .ToListAsync();
        return items
            .OrderBy(item => item.Section)
            .ThenBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .ToList();
    }

    public async Task<List<int>> GetCheckedShiftChecklistItemIdsAsync(
        string username,
        DateTime localDate)
    {
        var conn = await GetConnectionAsync();
        string dateCode = localDate.Date.ToString(
            "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var checks = await conn.Table<ShiftChecklistCheck>()
            .Where(check => check.Username == username &&
                            check.LocalDate == dateCode)
            .ToListAsync();
        var numbers = await conn.Table<ShiftChecklistNumber>()
            .Where(number => number.Username == username && number.LocalDate == dateCode)
            .ToListAsync();
        var items = await conn.Table<ShiftChecklistItem>()
            .Where(item => item.Username == username && !item.IsDeleted)
            .ToListAsync();
        var types = items.ToDictionary(item => item.Id, item => item.ItemType);
        return checks.Select(check => check.ChecklistItemId)
            .Where(id => types.GetValueOrDefault(id) == ShiftChecklistItemTypes.Tick)
            .Concat(numbers.Select(number => number.ChecklistItemId)
                .Where(id => types.GetValueOrDefault(id) == ShiftChecklistItemTypes.Number))
            .Distinct().ToList();
    }

    public async Task<List<ShiftChecklistNumber>> GetShiftChecklistNumbersAsync(
        string username, DateTime localDate)
    {
        var conn = await GetConnectionAsync();
        string dateCode = localDate.Date.ToString("yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);
        return await conn.Table<ShiftChecklistNumber>()
            .Where(number => number.Username == username && number.LocalDate == dateCode)
            .ToListAsync();
    }

    public async Task<int> AddShiftChecklistItemAsync(
        string username,
        string section,
        string text,
        string itemType = ShiftChecklistItemTypes.Tick)
    {
        var conn = await GetConnectionAsync();
        string dateCode = DateTime.Today.ToString(
            "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        int createdId = 0;
        await conn.RunInTransactionAsync(db =>
        {
            var sectionItems = db.Table<ShiftChecklistItem>()
                .Where(item => item.Username == username && item.Section == section && !item.IsDeleted).ToList();
            var created = new ShiftChecklistItem
            {
                Username = username, Section = section, Text = text, ItemType = itemType,
                SortOrder = sectionItems.Count == 0 ? 0 : sectionItems.Max(item => item.SortOrder) + 1
            };
            db.Insert(created);
            createdId = created.Id;
            UpdateShiftChecklistCompletion(db, username, section, dateCode, true);
        });
        _points.NotifyPointsChanged(username);
        return createdId;
    }

    public async Task UpdateShiftChecklistItemAsync(
        int itemId,
        string username,
        string text,
        string itemType)
    {
        var conn = await GetConnectionAsync();
        string dateCode = DateTime.Today.ToString("yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);
        await conn.RunInTransactionAsync(db =>
        {
            var item = db.Table<ShiftChecklistItem>()
                .FirstOrDefault(candidate => candidate.Id == itemId &&
                    candidate.Username == username && !candidate.IsDeleted);
            if (item == null) return;
            if (item.ItemType == ShiftChecklistItemTypes.Number &&
                itemType != ShiftChecklistItemTypes.Number)
                _points.DisableRulesUsingNumberItem(db, username, itemId);
            if (item.ItemType != ShiftChecklistItemTypes.Number &&
                itemType == ShiftChecklistItemTypes.Number)
                db.Execute("DELETE FROM shift_checklist_checks WHERE ChecklistItemId = ? AND Username = ? AND LocalDate = ?",
                    itemId, username, dateCode);
            if (item.ItemType != itemType)
                _points.ReconcileChecklistItemStat(db, username, itemId, dateCode, false);
            item.Text = text;
            item.ItemType = itemType;
            db.Update(item);
            UpdateShiftChecklistCompletion(db, username, item.Section, dateCode, true);
        });
        _points.NotifyPointsChanged(username);
    }

    public async Task SetShiftChecklistItemStyleAsync(
        int itemId,
        string username,
        int? stylePresetId,
        string? customFillColor,
        string? customFontColor)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE shift_checklist_items SET StylePresetId = ?, CustomFillColor = ?, CustomFontColor = ? WHERE Id = ? AND Username = ?",
            stylePresetId, customFillColor, customFontColor, itemId, username);
    }

    public async Task<List<ShiftChecklistSectionStyle>> GetShiftChecklistSectionStylesAsync(
        string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<ShiftChecklistSectionStyle>()
            .Where(style => style.Username == username)
            .ToListAsync();
    }

    public async Task SetShiftChecklistSectionStyleAsync(
        string username,
        string section,
        int? stylePresetId,
        string? customFillColor,
        string? customFontColor)
    {
        var conn = await GetConnectionAsync();
        var style = await conn.Table<ShiftChecklistSectionStyle>()
            .Where(candidate => candidate.Username == username && candidate.Section == section)
            .FirstOrDefaultAsync();
        if (style == null)
        {
            await conn.InsertAsync(new ShiftChecklistSectionStyle
            {
                Username = username,
                Section = section,
                StylePresetId = stylePresetId,
                CustomFillColor = customFillColor,
                CustomFontColor = customFontColor
            });
            return;
        }

        style.StylePresetId = stylePresetId;
        style.CustomFillColor = customFillColor;
        style.CustomFontColor = customFontColor;
        await conn.UpdateAsync(style);
    }

    public async Task DeleteShiftChecklistItemAsync(int itemId, string username)
    {
        var conn = await GetConnectionAsync();
        var item = await conn.Table<ShiftChecklistItem>()
            .Where(candidate => candidate.Id == itemId && candidate.Username == username)
            .FirstOrDefaultAsync();
        if (item == null) return;

        string dateCode = DateTime.Today.ToString(
            "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        await conn.RunInTransactionAsync(db =>
        {
            if (item.ItemType == ShiftChecklistItemTypes.Number)
                _points.DisableRulesUsingNumberItem(db, username, itemId);
            _points.DisableRulesUsingChecklistItem(db, username, itemId);
            db.Execute("UPDATE shift_checklist_items SET IsDeleted = 1 WHERE Id = ? AND Username = ?",
                itemId, username);
            UpdateShiftChecklistCompletion(db, username, item.Section, dateCode, true);
        });
        _points.NotifyPointsChanged(username);
    }

    public async Task MoveShiftChecklistItemAsync(
        int itemId,
        string username,
        int direction)
    {
        var conn = await GetConnectionAsync();
        var allItems = await conn.Table<ShiftChecklistItem>()
            .Where(item => item.Username == username && !item.IsDeleted)
            .ToListAsync();
        var item = allItems.FirstOrDefault(candidate => candidate.Id == itemId);
        if (item == null) return;

        var sectionItems = allItems
            .Where(candidate => candidate.Section == item.Section)
            .OrderBy(candidate => candidate.SortOrder)
            .ThenBy(candidate => candidate.Id)
            .ToList();
        int index = sectionItems.FindIndex(candidate => candidate.Id == itemId);
        int targetIndex = index + direction;
        if (index < 0 || targetIndex < 0 || targetIndex >= sectionItems.Count)
            return;

        var target = sectionItems[targetIndex];
        int currentOrder = item.SortOrder;
        item.SortOrder = target.SortOrder;
        target.SortOrder = currentOrder;
        if (item.SortOrder == target.SortOrder)
        {
            item.SortOrder = targetIndex;
            target.SortOrder = index;
        }

        await conn.RunInTransactionAsync(db =>
        {
            db.Update(item);
            db.Update(target);
        });
    }

    public async Task SetShiftChecklistItemCheckedAsync(
        int itemId,
        string username,
        DateTime localDate,
        bool isChecked)
    {
        var conn = await GetConnectionAsync();
        string dateCode = localDate.Date.ToString(
            "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        await conn.RunInTransactionAsync(db =>
        {
            var item = db.Table<ShiftChecklistItem>()
                .FirstOrDefault(candidate => candidate.Id == itemId && candidate.Username == username);
            if (item == null || item.IsDeleted || item.ItemType != ShiftChecklistItemTypes.Tick) return;
            db.Execute(
                "DELETE FROM shift_checklist_checks WHERE ChecklistItemId = ? AND Username = ? AND LocalDate = ?",
                itemId, username, dateCode);
            if (isChecked)
            {
                db.Insert(new ShiftChecklistCheck
                {
                    ChecklistItemId = itemId,
                    Username = username,
                    LocalDate = dateCode
                });
            }
            _points.ReconcileChecklistItemStat(db, username, itemId, dateCode, isChecked);
            UpdateShiftChecklistCompletion(db, username, item.Section, dateCode, true);
        });
        _points.NotifyPointsChanged(username);
    }

    public async Task SetShiftChecklistNumberAsync(int itemId, string username,
        DateTime localDate, int? value)
    {
        if (value < 0) throw new InvalidOperationException(AppStrings.ChecklistNumberInvalid);
        var conn = await GetConnectionAsync();
        string dateCode = localDate.Date.ToString("yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);
        await conn.RunInTransactionAsync(db =>
        {
            var item = db.Table<ShiftChecklistItem>().FirstOrDefault(candidate =>
                candidate.Id == itemId && candidate.Username == username &&
                !candidate.IsDeleted && candidate.ItemType == ShiftChecklistItemTypes.Number);
            if (item == null) return;
            var existing = db.Table<ShiftChecklistNumber>().FirstOrDefault(number =>
                number.ChecklistItemId == itemId && number.LocalDate == dateCode);
            if (value.HasValue)
            {
                if (existing == null)
                    db.Insert(new ShiftChecklistNumber
                    {
                        ChecklistItemId = itemId, Username = username,
                        LocalDate = dateCode, Value = value.Value
                    });
                else if (existing.Value != value.Value)
                {
                    existing.Value = value.Value;
                    db.Update(existing);
                }
            }
            else if (existing != null)
                db.Delete(existing);
            _points.ReconcileChecklistItemStat(db, username, itemId, dateCode, value.HasValue);
            UpdateShiftChecklistCompletion(db, username, item.Section, dateCode, true);
            _points.ReconcileNumberStat(db, username, itemId, dateCode);
        });
        _points.NotifyPointsChanged(username);
    }

    public async Task<int> GetShiftChecklistSectionStreakAsync(
        string username,
        string section,
        DateTime? localDate = null)
    {
        DateTime today = (localDate ?? DateTime.Today).Date;
        var conn = await GetConnectionAsync();
        int itemCount = await conn.Table<ShiftChecklistItem>()
            .Where(item => item.Username == username && item.Section == section && !item.IsDeleted)
            .CountAsync();
        if (itemCount == 0)
        {
            await UpdateShiftChecklistCompletionAsync(conn, username, section, today);
            return 0;
        }

        await UpdateShiftChecklistCompletionAsync(conn, username, section, today);
        var completions = await conn.Table<ShiftChecklistCompletion>()
            .Where(completion => completion.Username == username && completion.Section == section)
            .ToListAsync();
        var completedDates = completions
            .Select(completion => DateTime.TryParseExact(
                completion.LocalDate,
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out DateTime completedDate)
                    ? completedDate.Date
                    : (DateTime?)null)
            .Where(date => date.HasValue)
            .Select(date => date!.Value)
            .ToHashSet();

        DateTime cursor = completedDates.Contains(today)
            ? today
            : today.AddDays(-1);
        int streak = 0;
        while (completedDates.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }
        return streak;
    }

    private async Task UpdateShiftChecklistCompletionAsync(
        ISQLiteAsyncConnection conn,
        string username,
        string section,
        DateTime localDate,
        bool reconcilePoints = false)
    {
        string dateCode = localDate.Date.ToString(
            "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        await conn.RunInTransactionAsync(database =>
            UpdateShiftChecklistCompletion(database, username, section, dateCode, reconcilePoints));
    }

    internal void UpdateShiftChecklistCompletion(SQLiteConnection database,
        string username, string section, string dateCode, bool reconcilePoints)
    {
        var sectionItems = database.Table<ShiftChecklistItem>()
            .Where(item => item.Username == username && item.Section == section && !item.IsDeleted).ToList();
        var checkedIds = database.Table<ShiftChecklistCheck>()
            .Where(checkItem => checkItem.Username == username && checkItem.LocalDate == dateCode)
            .ToList().Select(checkItem => checkItem.ChecklistItemId).ToHashSet();
        var enteredIds = database.Table<ShiftChecklistNumber>()
            .Where(number => number.Username == username && number.LocalDate == dateCode)
            .ToList().Select(number => number.ChecklistItemId).ToHashSet();
        bool isComplete = sectionItems.Count > 0 &&
            sectionItems.All(item => item.ItemType == ShiftChecklistItemTypes.Number
                ? enteredIds.Contains(item.Id) : checkedIds.Contains(item.Id));
        bool wasComplete = database.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM shift_checklist_completions WHERE Username = ? AND Section = ? AND LocalDate = ?",
            username, section, dateCode) > 0;
        if (isComplete != wasComplete)
        {
            database.Execute(
                "DELETE FROM shift_checklist_completions WHERE Username = ? AND Section = ? AND LocalDate = ?",
                username, section, dateCode);
            if (isComplete)
                database.Insert(new ShiftChecklistCompletion
                {
                    Username = username, Section = section, LocalDate = dateCode
                });
        }
        if (reconcilePoints && (isComplete || wasComplete))
            _points.ReconcileChecklistAwards(database, username, section, dateCode, isComplete);
    }

    public async Task<int> SaveClientAsync(Client client)
    {
        var conn = await GetConnectionAsync();
        client.UpdatedAt = DateTime.UtcNow;
        if (client.Id == 0)
        {
            client.CreatedAt = DateTime.UtcNow;
            client.CallAttemptCount = 0;
            client.LastCalledDate = DateTime.UtcNow;
            int inserted = 0;
            await conn.RunInTransactionAsync(db =>
            {
                inserted = db.Insert(client);
                _points.RecordStat(db, client.Username, RewardStatCodes.LeadAdded,
                    client.Id, client.CreatedAt);
            });
            _points.NotifyPointsChanged(client.Username);
            return inserted;
        }
        // Editing a stale form must never overwrite a separately recorded attempt.
        return await conn.ExecuteAsync(
            "UPDATE clients SET Title = ?, Name = ?, PhoneNumber = ?, ClientNumber = ?, Notes = ?, ScheduledDate = ?, ClosingChance = ?, CategoryId = ?, AutoArchiveEnabled = ?, AutoArchiveDays = ?, UpdatedAt = ? WHERE Id = ? AND Username = ?",
            client.Title, client.Name, client.PhoneNumber, client.ClientNumber, client.Notes,
            client.ScheduledDate, client.ClosingChance, client.CategoryId,
            client.AutoArchiveEnabled, client.AutoArchiveDays, client.UpdatedAt, client.Id, client.Username);
    }

    public async Task<int> SaveArchivedClientDetailsAsync(Client client)
    {
        var conn = await GetConnectionAsync();
        int updated = await conn.ExecuteAsync(
            "UPDATE clients SET Title = ?, Name = ?, PhoneNumber = ?, ClientNumber = ?, Notes = ?, CategoryId = ?, LabelId = ?, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 1",
            client.Title, client.Name, client.PhoneNumber, client.ClientNumber, client.Notes,
            client.CategoryId, client.LabelId, DateTime.UtcNow, client.Id, client.Username);
        if (updated != 1) throw new InvalidOperationException(AppStrings.ArchivedLeadUnavailable);
        return updated;
    }

    public async Task ChangeArchivedOutcomeAsync(string username, int clientId, string newOutcome,
        bool keepLinkedSale, IReadOnlyList<int>? typeIds = null, IReadOnlyList<int>? conductIds = null)
    {
        var conn = await GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            var client = db.Table<Client>().FirstOrDefault(x => x.Id == clientId && x.Username == username);
            if (client == null || !client.IsArchived || client.ArchivedAt == null)
                throw new InvalidOperationException(AppStrings.ArchivedLeadUnavailable);
            string oldOutcome = AppStrings.NormalizeArchiveOutcome(client.ArchiveOutcome);
            if (oldOutcome == newOutcome) return;
            var linkedSale = db.Table<Sale>().Where(x => x.Username == username &&
                x.ArchivedClientId == clientId).OrderByDescending(x => x.Date).FirstOrDefault();
            if (oldOutcome == ArchiveOutcomeValues.Sold && newOutcome != ArchiveOutcomeValues.Sold &&
                linkedSale != null)
            {
                if (keepLinkedSale)
                    db.Execute("UPDATE sales SET ArchivedClientId = NULL WHERE Id = ? AND Username = ?",
                        linkedSale.Id, username);
                else
                {
                    db.Execute("DELETE FROM sale_type_links WHERE SaleId = ?", linkedSale.Id);
                    db.Execute("DELETE FROM sale_conduct_links WHERE SaleId = ?", linkedSale.Id);
                    db.Execute("DELETE FROM sales WHERE Id = ? AND Username = ?", linkedSale.Id, username);
                    _points.SyncSaleOccurrences(db, username, linkedSale.Id, null, []);
                }
            }
            string conducts = newOutcome == ArchiveOutcomeValues.Sold
                ? string.Join(", ", db.Table<SaleConduct>().Where(x => x.Username == username)
                    .ToList().Where(x => conductIds?.Contains(x.Id) == true).Select(x => x.Name))
                : "";
            int changed = db.Execute(
                "UPDATE clients SET ArchiveOutcome = ?, SaleConducs = ?, UpdatedAt = ? WHERE Id = ? AND Username = ? AND IsArchived = 1",
                newOutcome, conducts, DateTime.UtcNow, clientId, username);
            if (changed != 1) throw new InvalidOperationException(AppStrings.ArchivedLeadUnavailable);
            if (newOutcome == ArchiveOutcomeValues.Sold)
                SalesService.AddArchivedSale(db, client, client.ArchivedAt.Value, typeIds, conductIds, _points);
            _points.ReplaceArchiveOutcomeStat(db, username, clientId, client.ArchivedAt.Value,
                oldOutcome, newOutcome);
        });
        _points.NotifyPointsChanged(username);
    }

    public async Task<int> LogCallAttemptAsync(int clientId, string username)
    {
        var conn = await GetConnectionAsync();
        int total = 0;
        await conn.RunInTransactionAsync(db =>
        {
            DateTime calledAt = DateTime.UtcNow;
            LogCallAttempt(db, clientId, username, calledAt);
            _points.RecordAction(
                db,
                username,
                PointActionCodes.CallAttempt,
                clientId,
                calledAt);
            total = db.ExecuteScalar<int>("SELECT CallAttemptCount FROM clients WHERE Id = ?", clientId);
        });
        _points.NotifyPointsChanged(username);
        return total;
    }

    private static void LogCallAttempt(
        SQLiteConnection database,
        int clientId,
        string username,
        DateTime calledAt)
    {
        int changed = database.Execute(
            "UPDATE clients SET CallAttemptCount = CallAttemptCount + 1, UpdatedAt = ? WHERE Id = ? AND Username = ?",
            calledAt, clientId, username);
        if (changed != 1)
            throw new InvalidOperationException("The client no longer exists.");
        database.Execute(
            "UPDATE clients SET LastCalledDate = ? WHERE Id = ? AND Username = ?",
            calledAt, clientId, username);
    }

    public async Task DeleteClientAsync(int id)
    {
        var conn = await GetConnectionAsync();
        await conn.DeleteAsync<Client>(id);
    }

    public async Task<List<Client>> SearchClientsAsync(
        string username, string query)
    {
        var conn = await GetConnectionAsync();
        query = query.ToLowerInvariant();
        var all = await conn.Table<Client>()
            .Where(c => c.Username == username &&
                        !c.IsArchived &&
                        !c.IsExpired &&
                        c.LookoutId == null)
            .ToListAsync();
        return all.Where(c =>
            c.Name.ToLowerInvariant().Contains(query) ||
            c.PhoneNumber.Contains(query) ||
            c.ClientNumber.Contains(query) ||
            c.Notes.ToLowerInvariant().Contains(query))
            .OrderBy(c => c.Name)
            .ToList();
    }

    public async Task<List<Objection>> GetObjectionsAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Objection>()
            .Where(objection => objection.Username == username)
            .OrderBy(objection => objection.Text)
            .ToListAsync();
    }

    public async Task<Objection> AddObjectionAsync(string username, string text)
    {
        var conn = await GetConnectionAsync();
        var objections = await conn.Table<Objection>()
            .Where(objection => objection.Username == username)
            .ToListAsync();
        var existing = objections.FirstOrDefault(objection =>
            string.Equals(objection.Text.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase));
        if (existing != null) return existing;

        var objection = new Objection
        {
            Username = username,
            Text = text,
            CreatedAt = DateTime.UtcNow
        };
        await conn.InsertAsync(objection);
        return objection;
    }

    public async Task<List<ObjectionResponse>> GetObjectionResponsesAsync(
        string username,
        int objectionId)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<ObjectionResponse>()
            .Where(response =>
                response.Username == username &&
                response.ObjectionId == objectionId)
            .OrderBy(response => response.Text)
            .ToListAsync();
    }

    public async Task<ObjectionResponse> AddObjectionResponseAsync(
        string username,
        int objectionId,
        string text)
    {
        var conn = await GetConnectionAsync();
        var responses = await conn.Table<ObjectionResponse>()
            .Where(response =>
                response.Username == username &&
                response.ObjectionId == objectionId)
            .ToListAsync();
        var existing = responses.FirstOrDefault(response =>
            ObjectionSearch.IsExactMatch(response.Text, text));
        if (existing != null) return existing;

        var response = new ObjectionResponse
        {
            Username = username,
            ObjectionId = objectionId,
            Text = text.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        await conn.InsertAsync(response);
        return response;
    }

    public async Task RenameObjectionResponseAsync(
        int responseId,
        string username,
        string text)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE objection_responses SET Text = ? WHERE Id = ? AND Username = ?",
            text.Trim(), responseId, username);
    }

    public async Task<int> GetObjectionResponseEventCountAsync(
        int responseId,
        string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<ObjectionEvent>()
            .Where(objectionEvent =>
                objectionEvent.Username == username &&
                objectionEvent.ResponseId == responseId)
            .CountAsync();
    }

    public async Task DeleteObjectionResponseAsync(int responseId, string username)
    {
        var conn = await GetConnectionAsync();
        await conn.RunInTransactionAsync(database =>
        {
            database.Execute(
                "UPDATE objection_events SET ResponseId = NULL WHERE ResponseId = ? AND Username = ?",
                responseId, username);
            database.Execute(
                "DELETE FROM objection_responses WHERE Id = ? AND Username = ?",
                responseId, username);
        });
    }

    public async Task MergeObjectionResponsesAsync(
        int sourceResponseId,
        int targetResponseId,
        int objectionId,
        string username)
    {
        var conn = await GetConnectionAsync();
        await conn.RunInTransactionAsync(database =>
        {
            int sourceCount = database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM objection_responses WHERE Id = ? AND ObjectionId = ? AND Username = ?",
                sourceResponseId, objectionId, username);
            int targetCount = database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM objection_responses WHERE Id = ? AND ObjectionId = ? AND Username = ?",
                targetResponseId, objectionId, username);
            if (sourceCount == 0 || targetCount == 0) return;

            database.Execute(
                "UPDATE objection_events SET ResponseId = ? WHERE ResponseId = ? AND Username = ?",
                targetResponseId, sourceResponseId, username);
            database.Execute(
                "DELETE FROM objection_responses WHERE Id = ? AND Username = ?",
                sourceResponseId, username);
        });
    }

    public async Task RenameObjectionAsync(
        int objectionId,
        string username,
        string text)
    {
        var conn = await GetConnectionAsync();
        await conn.ExecuteAsync(
            "UPDATE objections SET Text = ? WHERE Id = ? AND Username = ?",
            text, objectionId, username);
    }

    public async Task<int> GetObjectionEventCountAsync(
        int objectionId,
        string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<ObjectionEvent>()
            .Where(objectionEvent =>
                objectionEvent.Username == username &&
                objectionEvent.ObjectionId == objectionId)
            .CountAsync();
    }

    public async Task DeleteObjectionAsync(int objectionId, string username)
    {
        var conn = await GetConnectionAsync();
        await conn.RunInTransactionAsync(database =>
        {
            database.Execute(
                "DELETE FROM objection_events WHERE ObjectionId = ? AND Username = ?",
                objectionId, username);
            database.Execute(
                "DELETE FROM objection_responses WHERE ObjectionId = ? AND Username = ?",
                objectionId, username);
            database.Execute(
                "DELETE FROM objections WHERE Id = ? AND Username = ?",
                objectionId, username);
            database.Execute(
                "DELETE FROM objection_calls WHERE Username = ? AND Id NOT IN (SELECT CallId FROM objection_events WHERE Username = ?)",
                username, username);
        });
    }

    public async Task SaveObjectionCallAsync(
        string username,
        int? categoryId,
        int? clientId,
        IReadOnlyList<PendingObjectionEvent> events)
    {
        var conn = await GetConnectionAsync();
        await conn.RunInTransactionAsync(database =>
        {
            DateTime loggedAt = DateTime.UtcNow;
            var call = new ObjectionCall
            {
                Username = username,
                CategoryId = categoryId,
                ClientId = clientId,
                LoggedAt = loggedAt
            };
            database.Insert(call);
            _points.RecordStat(database, username, RewardStatCodes.ObjectionCall,
                clientId, loggedAt);
            foreach (var pendingEvent in events)
            {
                database.Insert(new ObjectionEvent
                {
                    Username = username,
                    CallId = call.Id,
                    ObjectionId = pendingEvent.ObjectionId,
                    ResponseId = pendingEvent.ResponseId,
                    Outcome = pendingEvent.Outcome,
                    Words = pendingEvent.Words
                });
                _points.RecordStat(database, username, RewardStatCodes.ObjectionLogged,
                    clientId, loggedAt);
                string statCode = pendingEvent.Outcome switch
                {
                    ObjectionOutcomes.Passed => RewardStatCodes.ResponseWorked,
                    ObjectionOutcomes.Lost => RewardStatCodes.ResponseDidNotWork,
                    _ => ""
                };
                if (statCode.Length > 0)
                    _points.RecordStat(database, username, statCode, clientId, loggedAt);
            }
            _points.RecordAction(
                database,
                username,
                PointActionCodes.CallAttempt,
                clientId,
                loggedAt);
        });
        _points.NotifyPointsChanged(username);
    }

    public async Task<List<Client>> GetAllClientsForObjectionLinkAsync(string username)
    {
        var conn = await GetConnectionAsync();
        return await conn.Table<Client>()
            .Where(client => client.Username == username)
            .OrderBy(client => client.Name)
            .ToListAsync();
    }

    public async Task<List<ObjectionSummary>> GetObjectionSummariesAsync(
        string username,
        bool allLeadTypes,
        int? categoryId)
    {
        var conn = await GetConnectionAsync();
        var objections = await conn.Table<Objection>()
            .Where(objection => objection.Username == username)
            .ToListAsync();
        var calls = await conn.Table<ObjectionCall>()
            .Where(call => call.Username == username)
            .ToListAsync();
        var events = await conn.Table<ObjectionEvent>()
            .Where(objectionEvent => objectionEvent.Username == username)
            .ToListAsync();

        if (!allLeadTypes)
        {
            var includedCallIds = calls
                .Where(call => call.CategoryId == categoryId)
                .Select(call => call.Id)
                .ToHashSet();
            events = events
                .Where(objectionEvent => includedCallIds.Contains(objectionEvent.CallId))
                .ToList();
        }

        return objections
            .Select(objection =>
            {
                var objectionEvents = events
                    .Where(objectionEvent => objectionEvent.ObjectionId == objection.Id)
                    .ToList();
                return new ObjectionSummary(
                    objection,
                    objectionEvents.Count(objectionEvent =>
                        objectionEvent.Outcome == ObjectionOutcomes.Lost),
                    objectionEvents.Count(objectionEvent =>
                        objectionEvent.Outcome == ObjectionOutcomes.Passed));
            })
            .OrderByDescending(summary => summary.TotalCount)
            .ThenBy(summary => summary.Objection.Text, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<List<ObjectionResponseEffectiveness>> GetObjectionResponseEffectivenessAsync(
        int objectionId,
        string username,
        bool allLeadTypes,
        int? categoryId)
    {
        var conn = await GetConnectionAsync();
        var events = await conn.Table<ObjectionEvent>()
            .Where(objectionEvent =>
                objectionEvent.Username == username &&
                objectionEvent.ObjectionId == objectionId)
            .ToListAsync();
        var calls = await conn.Table<ObjectionCall>()
            .Where(call => call.Username == username)
            .ToListAsync();
        if (!allLeadTypes)
        {
            var includedCallIds = calls
                .Where(call => call.CategoryId == categoryId)
                .Select(call => call.Id)
                .ToHashSet();
            events = events
                .Where(objectionEvent => includedCallIds.Contains(objectionEvent.CallId))
                .ToList();
        }
        var responses = (await GetObjectionResponsesAsync(username, objectionId))
            .ToDictionary(response => response.Id);

        return events
            .GroupBy(objectionEvent => objectionEvent.ResponseId)
            .Select(group => new ObjectionResponseEffectiveness(
                group.Key.HasValue && responses.TryGetValue(group.Key.Value, out var response)
                    ? response
                    : null,
                group.Count(objectionEvent => objectionEvent.Outcome == ObjectionOutcomes.Passed),
                group.Count(objectionEvent => objectionEvent.Outcome == ObjectionOutcomes.Lost)))
            .OrderBy(effectiveness => effectiveness.IsLowData)
            .ThenByDescending(effectiveness => effectiveness.WorkedRate)
            .ThenByDescending(effectiveness => effectiveness.TotalCount)
            .ThenBy(effectiveness => effectiveness.Response?.Text, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<List<ObjectionResponseHistory>> GetObjectionResponseHistoryAsync(
        int objectionId,
        int? responseId,
        string username,
        bool allLeadTypes,
        int? categoryId)
    {
        var conn = await GetConnectionAsync();
        var events = await conn.Table<ObjectionEvent>()
            .Where(objectionEvent =>
                objectionEvent.Username == username &&
                objectionEvent.ObjectionId == objectionId &&
                objectionEvent.ResponseId == responseId)
            .ToListAsync();
        var calls = (await conn.Table<ObjectionCall>()
            .Where(call => call.Username == username)
            .ToListAsync())
            .ToDictionary(call => call.Id);
        var clients = (await conn.Table<Client>()
            .Where(client => client.Username == username)
            .ToListAsync())
            .ToDictionary(client => client.Id);

        return events
            .Where(objectionEvent => calls.TryGetValue(objectionEvent.CallId, out var call) &&
                (allLeadTypes || call.CategoryId == categoryId))
            .Select(objectionEvent =>
            {
                var call = calls[objectionEvent.CallId];
                string? clientName = call.ClientId.HasValue &&
                    clients.TryGetValue(call.ClientId.Value, out var client)
                        ? client.Name
                        : null;
                return new ObjectionResponseHistory(
                    call.LoggedAt,
                    objectionEvent.Outcome,
                    clientName);
            })
            .OrderByDescending(history => history.LoggedAt)
            .ToList();
    }

    public async Task<List<ObjectionLeadTypeCount>> GetObjectionLeadTypeCountsAsync(
        int objectionId,
        string username)
    {
        var conn = await GetConnectionAsync();
        var events = await conn.Table<ObjectionEvent>()
            .Where(objectionEvent =>
                objectionEvent.Username == username &&
                objectionEvent.ObjectionId == objectionId)
            .ToListAsync();
        var calls = (await conn.Table<ObjectionCall>()
            .Where(call => call.Username == username)
            .ToListAsync())
            .ToDictionary(call => call.Id);
        var categories = (await conn.Table<ClientCategory>()
            .Where(category => category.Username == username)
            .ToListAsync())
            .ToDictionary(category => category.Id);

        return events
            .Where(objectionEvent => calls.ContainsKey(objectionEvent.CallId))
            .GroupBy(objectionEvent => calls[objectionEvent.CallId].CategoryId)
            .Select(group =>
            {
                string? categoryName = group.Key.HasValue &&
                    categories.TryGetValue(group.Key.Value, out var category)
                        ? category.Name
                        : null;
                return new ObjectionLeadTypeCount(
                    group.Key,
                    categoryName,
                    group.Count(objectionEvent => objectionEvent.Outcome == ObjectionOutcomes.Lost),
                    group.Count(objectionEvent => objectionEvent.Outcome == ObjectionOutcomes.Passed));
            })
            .OrderByDescending(count => count.LostCount + count.PassedCount)
            .ThenBy(count => count.CategoryName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
