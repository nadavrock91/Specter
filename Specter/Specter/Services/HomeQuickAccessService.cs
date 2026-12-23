using Specter.Models;
using SQLite;

namespace Specter.Services;

public sealed class HomeQuickAccessService(ClientDatabaseService database)
{
    public async Task<HashSet<string>> GetPinnedAsync(string username)
    {
        var conn = await database.GetConnectionAsync();
        var visible = (await AppToolbarConfiguration.GetItemsAsync(database, username))
            .Where(item => item.IsVisibleOnHome).Select(item => item.Code)
            .ToHashSet(StringComparer.Ordinal);
        return (await conn.Table<HomeQuickAccessSetting>()
            .Where(item => item.Username == username).ToListAsync())
            .Where(item => visible.Contains(item.ButtonCode))
            .Select(item => item.ButtonCode).ToHashSet(StringComparer.Ordinal);
    }

    public async Task SetPinnedAsync(string username, string code, bool pinned)
    {
        var conn = await database.GetConnectionAsync();
        await conn.RunInTransactionAsync(db => SetPinned(db, username, code, pinned));
        AppToolbarConfiguration.NotifyReload();
    }

    internal static void SetPinned(SQLiteConnection db, string username, string code, bool pinned)
    {
        if (pinned && !db.Table<ToolbarItemSetting>().Any(item =>
            item.Username == username && item.DestinationCode == code && item.IsVisibleOnHome))
            throw new InvalidOperationException(AppStrings.HomePinRequiresVisible);
        db.Execute("DELETE FROM home_quick_access_settings WHERE Username = ? AND ButtonCode = ?",
            username, code);
        if (pinned)
            db.Insert(new HomeQuickAccessSetting { Username = username,
                ButtonCode = code, CreatedAt = DateTime.UtcNow });
    }

    internal static void RemoveHiddenPins(SQLiteConnection db, string username)
    {
        db.Execute("DELETE FROM home_quick_access_settings WHERE Username = ? AND ButtonCode IN " +
            "(SELECT DestinationCode FROM toolbar_items WHERE Username = ? AND IsVisibleOnHome = 0)",
            username, username);
    }
}
