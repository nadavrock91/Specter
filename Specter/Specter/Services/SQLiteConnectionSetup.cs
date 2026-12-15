using SQLite;

namespace Specter.Services;

public static class SQLiteConnectionSetup
{
    public const int BusyTimeoutMilliseconds = 10_000;

    public static async Task ConfigureAsync(SQLiteAsyncConnection connection)
    {
        await connection.ExecuteAsync($"PRAGMA busy_timeout={BusyTimeoutMilliseconds}");
        await connection.ExecuteScalarAsync<string>("PRAGMA journal_mode=WAL");
    }
}
