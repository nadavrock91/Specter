using SQLite;
using System.Diagnostics;

namespace Specter.Services;

public sealed class DatabaseAccessException : Exception
{
    public DatabaseAccessException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public static class SQLiteConnectionSetup
{
    public const int BusyTimeoutMilliseconds = 10_000;

    public static async Task<bool> CheckPasswordAsync(
        string databasePath,
        string password,
        bool readOnly = false)
    {
        SQLiteAsyncConnection? connection = null;
        try
        {
            var options = readOnly
                ? new SQLiteConnectionString(databasePath,
                    SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.FullMutex,
                    storeDateTimeAsTicks: false, key: password)
                : new SQLiteConnectionString(databasePath,
                    storeDateTimeAsTicks: false, key: password);
            connection = new SQLiteAsyncConnection(options);
            await connection.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM sqlite_master");
            return true;
        }
        catch (SQLiteException exception)
            when (exception.Result == SQLite3.Result.NonDBFile)
        {
            return false;
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"[Database.PasswordCheck] {Path.GetFileName(databasePath)}: " +
                $"{exception.GetType().FullName}: {exception.Message}");
            throw new DatabaseAccessException(exception.Message, exception);
        }
        finally
        {
            if (connection != null)
            {
                try
                {
                    await connection.CloseAsync();
                }
                catch (Exception exception)
                {
                    Debug.WriteLine(
                        $"[Database.PasswordCheck.Close] {Path.GetFileName(databasePath)}: " +
                        $"{exception.GetType().FullName}: {exception.Message}");
                }
            }
        }
    }

    public static async Task ConfigureAsync(SQLiteAsyncConnection connection)
    {
        await connection.SetBusyTimeoutAsync(
            TimeSpan.FromMilliseconds(BusyTimeoutMilliseconds));
        try
        {
            await connection.ExecuteScalarAsync<string>("PRAGMA journal_mode=WAL");
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"[Database.WAL] {Path.GetFileName(connection.DatabasePath)}: " +
                $"{exception.GetType().FullName}: {exception.Message}. " +
                "Continuing with the current journal mode.");
        }
    }
}
