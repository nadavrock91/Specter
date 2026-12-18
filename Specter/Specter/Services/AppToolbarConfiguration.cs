using Microsoft.Maui.Storage;
using Specter.Models;

namespace Specter.Services;

public enum AppToolbarDestination
{
    Home,
    Clients,
    Calendar,
    Queue,
    Points,
    QuickCall,
    LogObjections,
    Objections,
    ShiftChecklist,
    Expired,
    Archived,
    Lookouts,
    Stats,
    Settings,
    Sync,
    Privacy,
    Upload,
    Download,
    Commands
}

public sealed record AppToolbarItem(string Code, AppToolbarDestination Destination, bool IsVisible);

public static class AppToolbarConfiguration
{
    private const string PreferenceKey = "app_toolbar_items_v1";

    public const string ClientsCode = "clients";
    public const string CalendarCode = "calendar";
    public const string QueueCode = "queue";
    public const string PointsCode = "points";
    public const string QuickCallCode = "quick_call";
    public const string LogObjectionsCode = "log_objections";
    public const string ObjectionsCode = "objections";
    public const string ShiftChecklistCode = "shift_checklist";
    public const string ExpiredCode = "expired";
    public const string ArchivedCode = "archived";
    public const string LookoutsCode = "lookouts";
    public const string StatsCode = "stats";
    public const string SettingsCode = "settings";
    public const string SyncCode = "sync";
    public const string PrivacyCode = "privacy";
    public const string UploadCode = "upload";
    public const string DownloadCode = "download";
    public const string CommandsCode = "commands";

    private static readonly IReadOnlyList<(string Code, AppToolbarDestination Destination, bool DefaultVisible)>
        Available =
        [
            (ClientsCode, AppToolbarDestination.Clients, true),
            (CalendarCode, AppToolbarDestination.Calendar, true),
            (QueueCode, AppToolbarDestination.Queue, false),
            (PointsCode, AppToolbarDestination.Points, true),
            (QuickCallCode, AppToolbarDestination.QuickCall, true),
            (LogObjectionsCode, AppToolbarDestination.LogObjections, true),
            (ObjectionsCode, AppToolbarDestination.Objections, false),
            (ShiftChecklistCode, AppToolbarDestination.ShiftChecklist, true),
            (ExpiredCode, AppToolbarDestination.Expired, false),
            (ArchivedCode, AppToolbarDestination.Archived, false),
            (LookoutsCode, AppToolbarDestination.Lookouts, false),
            (StatsCode, AppToolbarDestination.Stats, false),
            (SettingsCode, AppToolbarDestination.Settings, false),
            (SyncCode, AppToolbarDestination.Sync, false),
            (PrivacyCode, AppToolbarDestination.Privacy, true),
            (UploadCode, AppToolbarDestination.Upload, true),
            (DownloadCode, AppToolbarDestination.Download, true),
            (CommandsCode, AppToolbarDestination.Commands, true)
        ];

    public static IReadOnlyList<string> DestinationCodes => Available.Select(item => item.Code).ToList();
    public static IReadOnlyList<ToolbarItemSetting> DefaultRows => Available
        .Select((item, index) => new ToolbarItemSetting
        {
            DestinationCode = item.Code,
            IsVisible = item.DefaultVisible,
            SortOrder = index
        }).ToList();

    public static event Action? Changed;

    public static async Task<IReadOnlyList<AppToolbarItem>> GetItemsAsync(
        ClientDatabaseService database, string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return CreateDefaults();
        string saved = Preferences.Get(PreferenceKey, "");
        var initial = string.IsNullOrWhiteSpace(saved)
            ? CreateDefaults() : ParseLegacy(saved);
        var rows = await database.GetOrCreateToolbarItemsAsync(
            username,
            ToRows(initial),
            ToRows(CreateDefaults()));
        if (rows.Count > 0 && !string.IsNullOrWhiteSpace(saved))
            Preferences.Remove(PreferenceKey);
        var definitions = Available.ToDictionary(item => item.Code, StringComparer.Ordinal);
        return rows.Where(row => definitions.ContainsKey(row.DestinationCode))
            .Select(row => new AppToolbarItem(row.DestinationCode,
                definitions[row.DestinationCode].Destination, row.IsVisible))
            .ToList();
    }

    private static IReadOnlyList<AppToolbarItem> ParseLegacy(string saved)
    {
        var definitions = Available.ToDictionary(item => item.Code, StringComparer.Ordinal);
        var items = new List<AppToolbarItem>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string entry in saved.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = entry.Split(':', 2);
            if (parts.Length != 2 ||
                !definitions.TryGetValue(parts[0], out var definition) ||
                !seen.Add(parts[0]))
            {
                continue;
            }

            items.Add(new AppToolbarItem(
                definition.Code,
                definition.Destination,
                parts[1] == "1"));
        }

        foreach (var definition in Available)
        {
            if (seen.Add(definition.Code))
            {
                var added = new AppToolbarItem(
                    definition.Code,
                    definition.Destination,
                    definition.Code is UploadCode or DownloadCode or CommandsCode);
                if (definition.Code is UploadCode or DownloadCode)
                {
                    int privacyIndex = items.FindIndex(item => item.Code == PrivacyCode);
                    int uploadIndex = items.FindIndex(item => item.Code == UploadCode);
                    int insertAfter = definition.Code == DownloadCode && uploadIndex >= 0
                        ? uploadIndex : privacyIndex;
                    if (insertAfter >= 0) items.Insert(insertAfter + 1, added);
                    else items.Add(added);
                }
                else items.Add(added);
            }
        }

        return items;
    }

    public static async Task SaveAsync(ClientDatabaseService database, string username,
        IReadOnlyList<AppToolbarItem> items)
    {
        var availableCodes = Available.Select(item => item.Code).ToHashSet(StringComparer.Ordinal);
        var normalized = items
            .Where(item => availableCodes.Contains(item.Code))
            .DistinctBy(item => item.Code)
            .ToList();
        foreach (var definition in Available)
        {
            if (normalized.All(item => item.Code != definition.Code))
            {
                normalized.Add(new AppToolbarItem(
                    definition.Code,
                    definition.Destination,
                    definition.DefaultVisible));
            }
        }

        await database.SaveToolbarItemsAsync(username, ToRows(normalized));
        Changed?.Invoke();
    }

    public static async Task ResetAsync(ClientDatabaseService database, string username)
    {
        await database.SaveToolbarItemsAsync(username, ToRows(CreateDefaults()));
        Preferences.Remove(PreferenceKey);
        Changed?.Invoke();
    }

    public static void NotifyReload() => Changed?.Invoke();

    private static List<ToolbarItemSetting> ToRows(IReadOnlyList<AppToolbarItem> items) =>
        items.Select((item, index) => new ToolbarItemSetting
        {
            DestinationCode = item.Code,
            IsVisible = item.IsVisible,
            SortOrder = index
        }).ToList();

    private static IReadOnlyList<AppToolbarItem> CreateDefaults() => Available
        .Select(item => new AppToolbarItem(item.Code, item.Destination, item.DefaultVisible))
        .ToList();
}
