using SQLite;

namespace Specter.Services;

public static class EncryptedDatabaseBackup
{
    private const string BackupSchema = "specter_online_backup";

    public static async Task CreateAsync(
        SQLiteAsyncConnection source,
        string destinationPath,
        string password)
    {
        if (File.Exists(destinationPath))
            throw new IOException("The backup destination already exists.");

        await source.ExecuteAsync(
            $"ATTACH DATABASE ? AS {BackupSchema} KEY ?",
            destinationPath,
            password);
        try
        {
            await source.RunInTransactionAsync(database =>
            {
                database.ExecuteScalar<string>(
                    $"SELECT sqlcipher_export('{BackupSchema}')");
            });
        }
        finally
        {
            await source.ExecuteAsync($"DETACH DATABASE {BackupSchema}");
        }
    }
}
