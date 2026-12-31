using Specter.Models;

namespace Specter.Services;

// Preferences are read only to seed the first row for a user. The database is
// authoritative after that row exists, including after a sync download.
public static class LeadSetupSettingsService
{
    public static readonly IReadOnlyList<string> SettingNames =
        ["expiry_enabled", "expiry_days", "auto_archive_new_leads", "auto_archive_default_days"];
    private static readonly object Gate = new();
    private static LeadSetupSettings _current = new();
    private static ClientDatabaseService? _database;
    private static string _username = "";

    public static LeadSetupSettings Current
    {
        get { lock (Gate) return Copy(_current); }
    }

    public static async Task InitializeAsync(ClientDatabaseService database, string username,
        ILegacyLeadSettingsSource legacySource, IReadOnlyList<string> accountUsernames)
    {
        var connection = await database.GetConnectionAsync();
        var legacyImport = legacySource.Capture();
        LeadSetupSettings? row = null;
        await connection.RunInTransactionAsync(db =>
        {
            var legacy = legacyImport?.Settings;
            if (legacy != null)
            {
                foreach (string accountUsername in accountUsernames
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal))
                    db.Execute("INSERT OR IGNORE INTO lead_setup_settings (Username, ExpiryEnabled, ExpiryDays, AutoArchiveNewLeads, AutoArchiveDefaultDays, AskPointsWhenCreatingChecklistItems, CalendarDefaultTab, CalendarDayChipLimit) VALUES (?, ?, ?, ?, ?, 1, 'leads', 4)",
                        accountUsername, legacy.ExpiryEnabled, legacy.ExpiryDays,
                        legacy.AutoArchiveNewLeads, legacy.AutoArchiveDefaultDays);
            }
            row = db.Find<LeadSetupSettings>(username);
        });
        row ??= new LeadSetupSettings { Username = username };
        lock (Gate)
        {
            _database = database;
            _username = username;
            _current = Copy(row);
        }
        if (await connection.FindAsync<LeadSetupSettings>(username) != null)
            legacyImport?.Clear();
    }

    public static async Task ReloadAsync()
    {
        ClientDatabaseService? database;
        string username;
        lock (Gate) { database = _database; username = _username; }
        if (database == null || username.Length == 0) return;
        var connection = await database.GetConnectionAsync();
        var row = await connection.FindAsync<LeadSetupSettings>(username);
        if (row == null)
        {
            LeadSetupSettings retained;
            lock (Gate) retained = Copy(_current);
            retained.Username = username;
            await connection.ExecuteAsync(
                "INSERT OR IGNORE INTO lead_setup_settings (Username, ExpiryEnabled, ExpiryDays, AutoArchiveNewLeads, AutoArchiveDefaultDays, AskPointsWhenCreatingChecklistItems, CalendarDefaultTab, CalendarDayChipLimit) VALUES (?, ?, ?, ?, ?, ?, ?, ?)",
                retained.Username, retained.ExpiryEnabled, retained.ExpiryDays,
                retained.AutoArchiveNewLeads, retained.AutoArchiveDefaultDays,
                retained.AskPointsWhenCreatingChecklistItems, retained.CalendarDefaultTab,
                retained.CalendarDayChipLimit);
            row = await connection.FindAsync<LeadSetupSettings>(username)
                ?? throw new InvalidOperationException(AppStrings.LeadSettingsUnavailable);
        }
        lock (Gate) _current = Copy(row);
    }

    public static async Task SaveFieldAsync(string field, object value)
    {
        ClientDatabaseService database;
        string username;
        lock (Gate)
        {
            database = _database ?? throw new InvalidOperationException(AppStrings.LeadSettingsNotInitialized);
            username = _username;
        }
        await ReloadAsync();
        string column = field switch
        {
            nameof(LeadSetupSettings.ExpiryEnabled) => nameof(LeadSetupSettings.ExpiryEnabled),
            nameof(LeadSetupSettings.ExpiryDays) => nameof(LeadSetupSettings.ExpiryDays),
            nameof(LeadSetupSettings.AutoArchiveNewLeads) => nameof(LeadSetupSettings.AutoArchiveNewLeads),
            nameof(LeadSetupSettings.AutoArchiveDefaultDays) => nameof(LeadSetupSettings.AutoArchiveDefaultDays),
            nameof(LeadSetupSettings.AskPointsWhenCreatingChecklistItems) =>
                nameof(LeadSetupSettings.AskPointsWhenCreatingChecklistItems),
            nameof(LeadSetupSettings.CalendarDefaultTab) => nameof(LeadSetupSettings.CalendarDefaultTab),
            nameof(LeadSetupSettings.CalendarDayChipLimit) => nameof(LeadSetupSettings.CalendarDayChipLimit),
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        };
        var connection = await database.GetConnectionAsync();
        await connection.ExecuteAsync(
            $"UPDATE lead_setup_settings SET {column} = ? WHERE Username = ? AND {column} <> ?",
            value, username, value);
        await ReloadAsync();
    }

    public static void Reset()
    {
        lock (Gate) { _database = null; _username = ""; _current = new(); }
    }

    private static LeadSetupSettings Copy(LeadSetupSettings source) => new()
    {
        Username = source.Username,
        ExpiryEnabled = source.ExpiryEnabled,
        ExpiryDays = source.ExpiryDays,
        AutoArchiveNewLeads = source.AutoArchiveNewLeads,
        AutoArchiveDefaultDays = source.AutoArchiveDefaultDays,
        AskPointsWhenCreatingChecklistItems = source.AskPointsWhenCreatingChecklistItems,
        CalendarDefaultTab = source.CalendarDefaultTab,
        CalendarDayChipLimit = source.CalendarDayChipLimit
    };
}
