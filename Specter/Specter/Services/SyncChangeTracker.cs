using SQLite;

namespace Specter.Services;

// Triggers make the counter cover writes from SpecterTools and every service,
// including deletes and writes that do not touch an UpdatedAt column.
public static class SyncChangeTracker
{
    private const string MarkerTable = "sync_change_marker";

    public static void Install(SQLiteConnection connection)
    {
        connection.Execute(
            "CREATE TABLE IF NOT EXISTS sync_change_marker (Id INTEGER PRIMARY KEY, ChangeCounter INTEGER NOT NULL)");
        connection.Execute(
            "INSERT OR IGNORE INTO sync_change_marker (Id, ChangeCounter) VALUES (1, 0)");
        var tables = connection.Query<TableNameRow>(
            "SELECT name AS Name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'");
        foreach (var table in tables)
        {
            if (table.Name == MarkerTable) continue;
            string quotedTable = "\"" + table.Name.Replace("\"", "\"\"") + "\"";
            string triggerStem = "sync_track_" + Convert.ToHexString(
                System.Text.Encoding.UTF8.GetBytes(table.Name));
            foreach (string action in new[] { "INSERT", "UPDATE", "DELETE" })
            {
                connection.Execute($"CREATE TRIGGER IF NOT EXISTS \"{triggerStem}_{action}\" " +
                    $"AFTER {action} ON {quotedTable} BEGIN " +
                    "UPDATE sync_change_marker SET ChangeCounter = ChangeCounter + 1 WHERE Id = 1; END");
            }
        }
    }

    public static Task<long> ReadAsync(ISQLiteAsyncConnection connection) =>
        connection.ExecuteScalarAsync<long>(
            "SELECT ChangeCounter FROM sync_change_marker WHERE Id = 1");

    public static async Task<long> ReadIfPresentAsync(SQLiteAsyncConnection connection)
    {
        int exists = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'sync_change_marker'");
        return exists == 0 ? 0 : await ReadAsync(connection);
    }

    private sealed class TableNameRow
    {
        public string Name { get; set; } = "";
    }
}
