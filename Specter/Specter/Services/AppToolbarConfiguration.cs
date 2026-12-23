using Microsoft.Maui.Storage;
using System.Globalization;
using Specter.Models;

namespace Specter.Services;

public enum AppToolbarDestination
{
    Home,
    Clients,
    Calendar,
    Queue,
    MustCall,
    Points,
    QuickCall,
    LogObjections,
    Objections,
    ShiftChecklist,
    Expired,
    Archived,
    Lookouts,
    Stats,
    Calls,
    Sales,
    SalesGame,
    Settings,
    Sync,
    Privacy,
    Upload,
    Download,
    Commands,
    Language,
    Logout,
    AutoArchiveReview
}

public enum AppDestinationAction { Navigate, QuickCall, Privacy, Language, Logout, Upload, Download, AutoArchiveReview }

public sealed record AppDestinationDefinition(string Code, AppToolbarDestination Destination,
    AppDestinationAction Action, bool DefaultToolbarVisible, bool DefaultHomeVisible,
    int DefaultHomeOrder, string HomeColor = "#1565C0", int HomeHeight = 48,
    bool HomeBold = false, int HomeTopMargin = 0, int HomeBottomMargin = 8);

public sealed record AppToolbarItem(string Code, AppToolbarDestination Destination, bool IsVisible,
    bool IsVisibleOnHome = false, int ToolbarOrder = 0, int HomeOrder = 0,
    string HomeSortMode = HomeSortModes.Az);

public static class HomeSortModes
{
    public const string Manual = "manual";
    public const string Az = "az";
    public const string Za = "za";
    public static readonly string[] All = [Manual, Az, Za];
}

public static class AppToolbarConfiguration
{
    private const string PreferenceKey = "app_toolbar_items_v1";

    public const string ClientsCode = "clients";
    public const string CalendarCode = "calendar";
    public const string QueueCode = "queue";
    public const string MustCallCode = "must_call";
    public const string PointsCode = "points";
    public const string QuickCallCode = "quick_call";
    public const string LogObjectionsCode = "log_objections";
    public const string ObjectionsCode = "objections";
    public const string ShiftChecklistCode = "shift_checklist";
    public const string ExpiredCode = "expired";
    public const string ArchivedCode = "archived";
    public const string LookoutsCode = "lookouts";
    public const string StatsCode = "stats";
    public const string CallsCode = "calls";
    public const string SalesCode = "sales";
    public const string SalesGameCode = "sales_game";
    public const string SettingsCode = "settings";
    public const string SyncCode = "sync";
    public const string PrivacyCode = "privacy";
    public const string UploadCode = "upload";
    public const string DownloadCode = "download";
    public const string CommandsCode = "commands";
    public const string HomeCode = "home";
    public const string LanguageCode = "language";
    public const string LogoutCode = "logout";
    public const string AutoArchiveReviewCode = "auto_archive_review";

    public static readonly IReadOnlyList<AppDestinationDefinition> Registry =
    [
        new(HomeCode, AppToolbarDestination.Home, AppDestinationAction.Navigate, true, false, -1),
        new(ClientsCode, AppToolbarDestination.Clients, AppDestinationAction.Navigate, true, true, 0),
        new(CalendarCode, AppToolbarDestination.Calendar, AppDestinationAction.Navigate, true, true, 1),
        new(QueueCode, AppToolbarDestination.Queue, AppDestinationAction.Navigate, false, false, 30),
        new(MustCallCode, AppToolbarDestination.MustCall, AppDestinationAction.Navigate, true, true, 13),
        new(PointsCode, AppToolbarDestination.Points, AppDestinationAction.Navigate, true, false, 31),
        new(QuickCallCode, AppToolbarDestination.QuickCall, AppDestinationAction.QuickCall, true, false, 32, "#2E7D32"),
        new(LogObjectionsCode, AppToolbarDestination.LogObjections, AppDestinationAction.Navigate, true, true, 7, "#2E7D32", 56, true),
        new(ObjectionsCode, AppToolbarDestination.Objections, AppDestinationAction.Navigate, false, true, 8),
        new(ShiftChecklistCode, AppToolbarDestination.ShiftChecklist, AppDestinationAction.Navigate, true, true, 6),
        new(ExpiredCode, AppToolbarDestination.Expired, AppDestinationAction.Navigate, false, true, 3, "#6D4C41"),
        new(ArchivedCode, AppToolbarDestination.Archived, AppDestinationAction.Navigate, false, true, 2, "#424242"),
        new(LookoutsCode, AppToolbarDestination.Lookouts, AppDestinationAction.Navigate, false, true, 4),
        new(StatsCode, AppToolbarDestination.Stats, AppDestinationAction.Navigate, false, true, 5),
        new(CallsCode, AppToolbarDestination.Calls, AppDestinationAction.Navigate, false, true, 16),
        new(SalesCode, AppToolbarDestination.Sales, AppDestinationAction.Navigate, true, true, 14),
        new(SalesGameCode, AppToolbarDestination.SalesGame, AppDestinationAction.Navigate, false, true, 15),
        new(SettingsCode, AppToolbarDestination.Settings, AppDestinationAction.Navigate, false, true, 9, "#424242"),
        new(SyncCode, AppToolbarDestination.Sync, AppDestinationAction.Navigate, false, false, 33),
        new(PrivacyCode, AppToolbarDestination.Privacy, AppDestinationAction.Privacy, true, true, 12, "#424242", 40),
        new(UploadCode, AppToolbarDestination.Upload, AppDestinationAction.Upload, true, false, 34),
        new(DownloadCode, AppToolbarDestination.Download, AppDestinationAction.Download, true, false, 35),
        new(CommandsCode, AppToolbarDestination.Commands, AppDestinationAction.Navigate, true, false, 36),
        new(LanguageCode, AppToolbarDestination.Language, AppDestinationAction.Language, false, true, 11, "#424242", 40),
        new(LogoutCode, AppToolbarDestination.Logout, AppDestinationAction.Logout, false, true, 10, "", 48),
        new(AutoArchiveReviewCode, AppToolbarDestination.AutoArchiveReview, AppDestinationAction.AutoArchiveReview, false, false, 37, "#6D4C41")
    ];

    public static AppDestinationDefinition Definition(string code) =>
        Registry.First(item => item.Code == code);

    public static IReadOnlyList<string> DestinationCodes => Registry.Select(item => item.Code).ToList();
    public static IReadOnlyList<ToolbarItemSetting> DefaultRows => Registry
        .Select((item, index) => new ToolbarItemSetting
        {
            DestinationCode = item.Code,
            IsVisible = item.DefaultToolbarVisible,
            SortOrder = item.Code == HomeCode ? -1 : index - 1,
            IsVisibleOnHome = item.DefaultHomeVisible,
            HomeSortOrder = item.DefaultHomeOrder,
            HomeConfigured = true,
            HomeSortMode = item.Code == HomeCode ? HomeSortModes.Az : HomeSortModes.Manual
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
        var definitions = Registry.ToDictionary(item => item.Code, StringComparer.Ordinal);
        return rows.Where(row => definitions.ContainsKey(row.DestinationCode))
            .Select(row => new AppToolbarItem(row.DestinationCode,
                definitions[row.DestinationCode].Destination, row.IsVisible,
                row.IsVisibleOnHome, row.SortOrder, row.HomeSortOrder, row.HomeSortMode))
            .ToList();
    }

    public static string HomeSortMode(IReadOnlyList<AppToolbarItem> items)
    {
        string? mode = items.FirstOrDefault(item => item.Code == HomeCode)?.HomeSortMode;
        return mode != null && HomeSortModes.All.Contains(mode) ? mode : HomeSortModes.Az;
    }

    public static List<AppToolbarItem> OrderHomeItems(IEnumerable<AppToolbarItem> items, string mode)
    {
        if (mode == HomeSortModes.Manual)
            return items.OrderBy(item => item.HomeOrder).ToList();
        var culture = CultureInfo.GetCultureInfo(AppStrings.Language == AppLanguage.Hebrew ? "he-IL" : "en-US");
        var comparer = StringComparer.Create(culture, ignoreCase: true);
        var sorted = mode == HomeSortModes.Za
            ? items.OrderByDescending(item => AppStrings.HomeDestination(item.Code), comparer)
            : items.OrderBy(item => AppStrings.HomeDestination(item.Code), comparer);
        return sorted.ThenBy(item => item.HomeOrder).ToList();
    }

    public static string HomeRangeFor(string visibleLabel)
    {
        char first = visibleLabel.FirstOrDefault(char.IsLetter);
        if (AppStrings.Language == AppLanguage.Hebrew)
        {
            first = first switch { 'ך' => 'כ', 'ם' => 'מ', 'ן' => 'נ', 'ף' => 'פ', 'ץ' => 'צ', _ => first };
            const string letters = "אבגדהוזחטיכלמנסעפצקרשת";
            int index = letters.IndexOf(first);
            if (index >= 0) return AppStrings.HomeHebrewRange(index < 5 ? 0 : index < 10 ? 1 : index < 15 ? 2 : 3);
        }
        char upper = char.ToUpperInvariant(first);
        if (upper is >= 'A' and <= 'Z')
            return AppStrings.HomeEnglishRange(Math.Min((upper - 'A') / 5, 4));
        return AppStrings.HomeOtherRange;
    }

    public static async Task SaveHomeSortAsync(ClientDatabaseService database, string username, string mode)
    {
        if (!HomeSortModes.All.Contains(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        var items = (await GetItemsAsync(database, username)).ToList();
        int index = items.FindIndex(item => item.Code == HomeCode);
        if (index < 0) return;
        items[index] = items[index] with { HomeSortMode = mode };
        await SaveAsync(database, username, items);
    }

    private static IReadOnlyList<AppToolbarItem> ParseLegacy(string saved)
    {
        var definitions = Registry.ToDictionary(item => item.Code, StringComparer.Ordinal);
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

        foreach (var definition in Registry)
        {
            if (seen.Add(definition.Code))
            {
                var added = new AppToolbarItem(
                    definition.Code,
                    definition.Destination,
                    definition.DefaultToolbarVisible, definition.DefaultHomeVisible,
                    items.Count, definition.DefaultHomeOrder);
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

        return items.Select((item, index) => item with { ToolbarOrder = index }).ToList();
    }

    public static async Task SaveAsync(ClientDatabaseService database, string username,
        IReadOnlyList<AppToolbarItem> items)
    {
        var availableCodes = Registry.Select(item => item.Code).ToHashSet(StringComparer.Ordinal);
        var normalized = items
            .Where(item => availableCodes.Contains(item.Code))
            .DistinctBy(item => item.Code)
            .ToList();
        foreach (var definition in Registry)
        {
            if (normalized.All(item => item.Code != definition.Code))
            {
                normalized.Add(new AppToolbarItem(
                    definition.Code,
                    definition.Destination,
                    definition.DefaultToolbarVisible, definition.DefaultHomeVisible,
                    normalized.Count, definition.DefaultHomeOrder));
            }
        }

        ValidateReachability(normalized);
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
            IsVisible = item.Code == HomeCode || item.IsVisible,
            SortOrder = item.Code == HomeCode ? -1 : item.ToolbarOrder,
            IsVisibleOnHome = item.IsVisibleOnHome,
            HomeSortOrder = item.HomeOrder,
            HomeConfigured = true,
            HomeSortMode = item.Code == HomeCode ? item.HomeSortMode : HomeSortModes.Manual,
            HomeSortAzMigrationApplied = true
        }).ToList();

    public static void ValidateReachability(IReadOnlyList<AppToolbarItem> items)
    {
        foreach (string code in new[] { SettingsCode, LogoutCode })
        {
            var item = items.FirstOrDefault(item => item.Code == code);
            if (item is not null && !item.IsVisible && !item.IsVisibleOnHome)
                throw new InvalidOperationException(code == SettingsCode
                    ? AppStrings.KeepSettingsReachable : AppStrings.KeepLogoutReachable);
        }
    }

    private static IReadOnlyList<AppToolbarItem> CreateDefaults() => Registry
        .Select((item, index) => new AppToolbarItem(item.Code, item.Destination,
            item.DefaultToolbarVisible, item.DefaultHomeVisible, index - 1, item.DefaultHomeOrder,
            item.Code == HomeCode ? HomeSortModes.Az : HomeSortModes.Manual))
        .ToList();
}
