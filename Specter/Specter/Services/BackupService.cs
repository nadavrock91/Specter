namespace Specter.Services;

public class BackupService
{
    private const string AccountDatabaseFileName = "specter.db";
    private const string ClientDatabaseFileName = "specter_clients.db";

    private readonly DatabaseService _db;
    private readonly ClientDatabaseService _clientDb;
    private readonly ISpecterDataPathProvider _paths;
    private readonly IDeviceAccessPolicy _access;
    private readonly SemaphoreSlim _operationLock = new(1, 1);

    private string BackupFolder => Path.Combine(_paths.DataDirectory, "Backups");
    private string AccountDatabasePath => _db.DatabasePath;
    private string ClientDatabasePath => _clientDb.DatabasePath;

    public BackupService(
        DatabaseService db,
        ClientDatabaseService clientDb,
        ISpecterDataPathProvider paths, IDeviceAccessPolicy access)
    {
        _db = db;
        _clientDb = clientDb;
        _paths = paths;
        _access = access;
        if (!_access.IsReadOnly) Directory.CreateDirectory(BackupFolder);
    }

    /// <summary>
    /// Creates an encrypted backup set containing both application databases.
    /// SQLCipher exports each live database to a keyed, transactionally consistent
    /// snapshot, so another process may remain connected while the backup runs.
    /// </summary>
    public async Task<(bool success, string message)> AutoBackupAsync(string reason = "auto")
    {
        if (_access.IsReadOnly) return (false, AppStrings.ReadOnlyOnDevice);
        var result = await CreateBackupSetAsync(reason);
        if (result.success)
            await CleanupOldBackupsAsync(BackupFolder);

        if (!result.success)
            System.Diagnostics.Debug.WriteLine($"Auto backup failed: {result.message}");

        return (result.success, result.message);
    }

    /// <summary>
    /// Creates a manual encrypted backup set containing both application databases.
    /// </summary>
    public async Task<(bool success, string message, string? filePath)> ManualBackupAsync()
    {
        if (_access.IsReadOnly) return (false, AppStrings.ReadOnlyOnDevice, null);
        var result = await CreateBackupSetAsync("manual");
        if (!result.success)
            return (false, AppStrings.BackupDatabasesFailed(result.message), null);

        await CleanupOldBackupsAsync(BackupFolder);

        string message = AppStrings.ManualBackupSuccess(
            Path.GetFileName(result.backupPath), BackupFolder);

        return (true, message, result.backupPath);
    }

    /// <summary>
    /// Restores a timestamped backup set or a legacy account-only .db backup.
    /// Legacy backups replace only specter.db and leave specter_clients.db untouched.
    /// </summary>
    public async Task<(bool success, string message)> RestoreFromDbFileAsync(string sourcePath)
    {
        if (_access.IsReadOnly) return (false, AppStrings.ReadOnlyOnDevice);
        await _operationLock.WaitAsync();
        try
        {
            var sources = ResolveRestoreSources(sourcePath);
            if (!sources.success)
                return (false, sources.message);

            string token = Guid.NewGuid().ToString("N");
            string stagedAccount = Path.Combine(_paths.DataDirectory, $".restore_{token}_{AccountDatabaseFileName}");
            string stagedClients = Path.Combine(_paths.DataDirectory, $".restore_{token}_{ClientDatabaseFileName}");
            string previousAccount = Path.Combine(_paths.DataDirectory, $".previous_{token}_{AccountDatabaseFileName}");
            string previousClients = Path.Combine(_paths.DataDirectory, $".previous_{token}_{ClientDatabaseFileName}");

            bool restoreClients = sources.clientSourcePath != null;
            bool accountReplaced = false;
            bool clientsReplaced = false;

            try
            {
                File.Copy(sources.accountSourcePath!, stagedAccount, overwrite: false);
                if (restoreClients)
                    File.Copy(sources.clientSourcePath!, stagedClients, overwrite: false);

                await CloseDatabaseConnectionsAsync();

                if (File.Exists(AccountDatabasePath))
                    File.Copy(AccountDatabasePath, previousAccount, overwrite: false);
                if (restoreClients && File.Exists(ClientDatabasePath))
                    File.Copy(ClientDatabasePath, previousClients, overwrite: false);

                DeleteSidecarFiles(AccountDatabasePath);
                File.Move(stagedAccount, AccountDatabasePath, overwrite: true);
                accountReplaced = true;

                if (restoreClients)
                {
                    DeleteSidecarFiles(ClientDatabasePath);
                    File.Move(stagedClients, ClientDatabasePath, overwrite: true);
                    clientsReplaced = true;
                }

                DeleteIfExists(previousAccount);
                DeleteIfExists(previousClients);

                string restoredFiles = AppStrings.RestoredFiles(restoreClients);
                return (true, AppStrings.RestoreSuccess(
                    restoredFiles, Path.GetFileName(sourcePath)));
            }
            catch (Exception ex)
            {
                try
                {
                    if (File.Exists(previousAccount))
                        File.Move(previousAccount, AccountDatabasePath, overwrite: true);
                    else if (accountReplaced)
                        DeleteIfExists(AccountDatabasePath);

                    if (restoreClients)
                    {
                        if (File.Exists(previousClients))
                            File.Move(previousClients, ClientDatabasePath, overwrite: true);
                        else if (clientsReplaced)
                            DeleteIfExists(ClientDatabasePath);
                    }
                }
                catch (Exception rollbackException)
                {
                    return (false, AppStrings.RestoreAndRollbackFailed(
                        ex.Message, rollbackException.Message));
                }

                return (false, AppStrings.RestoreFailed(ex.Message));
            }
            finally
            {
                DeleteIfExists(stagedAccount);
                DeleteIfExists(stagedClients);
            }
        }
        catch (Exception ex)
        {
            return (false, AppStrings.RestoreFailed(ex.Message));
        }
        finally
        {
            _operationLock.Release();
        }
    }

    /// <summary>
    /// Deletes both current database files and their SQLite sidecars.
    /// </summary>
    public async Task<(bool success, string message)> DeleteCurrentDatabase()
    {
        if (_access.IsReadOnly) return (false, AppStrings.ReadOnlyOnDevice);
        await _operationLock.WaitAsync();
        try
        {
            bool accountExists = File.Exists(AccountDatabasePath);
            bool clientsExist = File.Exists(ClientDatabasePath);
            if (!accountExists && !clientsExist)
                return (false, AppStrings.NoDatabaseFiles);

            await CloseDatabaseConnectionsAsync();
            DeleteDatabaseAndSidecars(AccountDatabasePath);
            DeleteDatabaseAndSidecars(ClientDatabasePath);

            return (true, AppStrings.DatabasesDeleted);
        }
        catch (Exception ex)
        {
            return (false, AppStrings.DeleteDatabasesFailed(ex.Message));
        }
        finally
        {
            _operationLock.Release();
        }
    }

    /// <summary>
    /// Lists one entry per timestamped backup set plus legacy account-only files.
    /// </summary>
    public List<BackupFileInfo> GetBackupFiles()
    {
        try
        {
            if (!Directory.Exists(BackupFolder))
                return new List<BackupFileInfo>();

            var sets = Directory.GetDirectories(BackupFolder, "specter_*", SearchOption.TopDirectoryOnly)
                .Where(directory => File.Exists(Path.Combine(directory, AccountDatabaseFileName)))
                .Select(directory => new BackupFileInfo
                {
                    FilePath = directory,
                    FileName = Path.GetFileName(directory),
                    CreatedAt = Directory.GetCreationTime(directory),
                    SizeBytes = GetDirectorySize(directory),
                    Reason = ExtractReasonFromFileName(Path.GetFileName(directory)),
                    IsBackupSet = true,
                    HasClientDatabase = File.Exists(Path.Combine(directory, ClientDatabaseFileName))
                });

            var legacyFiles = Directory.GetFiles(BackupFolder, "specter_*", SearchOption.TopDirectoryOnly)
                .Where(path => path.EndsWith(".db", StringComparison.OrdinalIgnoreCase) ||
                               path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .Select(path => new BackupFileInfo
                {
                    FilePath = path,
                    FileName = Path.GetFileName(path),
                    CreatedAt = File.GetCreationTime(path),
                    SizeBytes = new FileInfo(path).Length,
                    Reason = ExtractReasonFromFileName(Path.GetFileName(path)),
                    IsBackupSet = false,
                    HasClientDatabase = false
                });

            return sets.Concat(legacyFiles)
                .OrderByDescending(backup => backup.CreatedAt)
                .ToList();
        }
        catch
        {
            return new List<BackupFileInfo>();
        }
    }

    /// <summary>
    /// Deletes a complete timestamped backup set or one legacy backup file.
    /// </summary>
    public bool DeleteBackup(string filePath)
    {
        try
        {
            string fullPath = Path.GetFullPath(filePath);
            if (!IsInsideBackupFolder(fullPath))
                return false;

            if (Directory.Exists(fullPath))
            {
                Directory.Delete(fullPath, recursive: true);
                return true;
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Removes complete backup sets and legacy backup files older than keepDays.
    /// </summary>
    public async Task CleanupOldBackupsAsync(
        string backupDir,
        string pattern = "specter_*",
        int keepDays = 30)
    {
        await Task.Run(() =>
        {
            try
            {
                if (!Directory.Exists(backupDir)) return;

                var cutoff = DateTime.Now.AddDays(-keepDays);
                var directories = Directory.GetDirectories(backupDir, "specter_*", SearchOption.TopDirectoryOnly);
                var files = Directory.GetFiles(backupDir, pattern, SearchOption.TopDirectoryOnly);

                foreach (string path in directories.Concat(files))
                {
                    DateTime createdAt = TryExtractDate(Path.GetFileName(path), out DateTime date)
                        ? date
                        : Directory.Exists(path)
                            ? Directory.GetCreationTime(path)
                            : File.GetCreationTime(path);

                    if (createdAt >= cutoff) continue;

                    try
                    {
                        if (Directory.Exists(path))
                            Directory.Delete(path, recursive: true);
                        else if (File.Exists(path))
                            File.Delete(path);

                        System.Diagnostics.Debug.WriteLine(
                            $"[BACKUP] Deleted old backup set: {Path.GetFileName(path)}");
                    }
                    catch
                    {
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BACKUP] Cleanup error: {ex.Message}");
            }
        });
    }

    public async Task CleanupAllBackupsAsync()
    {
        await CleanupOldBackupsAsync(BackupFolder, "specter_*", 30);
    }

    public long GetTotalBackupSize()
    {
        try
        {
            if (!Directory.Exists(BackupFolder))
                return 0;

            return Directory.GetFiles(BackupFolder, "*", SearchOption.AllDirectories)
                .Sum(path => new FileInfo(path).Length);
        }
        catch
        {
            return 0;
        }
    }

    public string GetBackupFolderPath() => BackupFolder;

    private async Task<(bool success, string message, string? backupPath)> CreateBackupSetAsync(string reason)
    {
        await _operationLock.WaitAsync();
        string? stagingPath = null;
        try
        {
            if (!File.Exists(AccountDatabasePath))
                return (false, AppStrings.NoAccountDatabase, null);

            if (!File.Exists(ClientDatabasePath))
            {
                if (!_clientDb.HasPassword)
                    return (false, AppStrings.NoLeadDatabase, null);

                await _clientDb.GetConnectionAsync();
            }

            if (!File.Exists(ClientDatabasePath))
                return (false, AppStrings.NoLeadDatabase, null);

            string normalizedReason = NormalizeReason(reason);
            int iteration = GetNextIteration(normalizedReason);
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string folderName = $"specter_{normalizedReason}_{timestamp}_{iteration}";
            string backupPath = Path.Combine(BackupFolder, folderName);

            stagingPath = Path.Combine(BackupFolder, $".creating_{Guid.NewGuid():N}");
            Directory.CreateDirectory(stagingPath);

            await _db.BackupToAsync(Path.Combine(stagingPath, AccountDatabaseFileName));
            await _clientDb.BackupToAsync(Path.Combine(stagingPath, ClientDatabaseFileName));
            Directory.Move(stagingPath, backupPath);
            stagingPath = null;

            return (true, AppStrings.BackupCreated(folderName), backupPath);
        }
        catch (Exception ex)
        {
            return (false, AppStrings.BackupCreationFailed(ex.Message), null);
        }
        finally
        {
            if (stagingPath != null && Directory.Exists(stagingPath))
            {
                try { Directory.Delete(stagingPath, recursive: true); } catch { }
            }

            _operationLock.Release();
        }
    }

    private async Task CloseDatabaseConnectionsAsync()
    {
        await _clientDb.CloseConnectionAsync();
        await _db.CloseConnectionAsync();
    }

    private (bool success, string message, string? accountSourcePath, string? clientSourcePath)
        ResolveRestoreSources(string sourcePath)
    {
        if (Directory.Exists(sourcePath))
        {
            string accountPath = Path.Combine(sourcePath, AccountDatabaseFileName);
            string clientPath = Path.Combine(sourcePath, ClientDatabaseFileName);
            if (!File.Exists(accountPath))
                return (false, AppStrings.BackupMissingAccount, null, null);
            if (!File.Exists(clientPath))
                return (false, AppStrings.BackupMissingLeads, null, null);

            return (true, "", accountPath, clientPath);
        }

        if (!File.Exists(sourcePath))
            return (false, AppStrings.BackupNotFound, null, null);

        if (!sourcePath.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
            return (false, AppStrings.OnlyDatabaseBackups, null, null);

        string? siblingClients = null;
        if (string.Equals(Path.GetFileName(sourcePath), AccountDatabaseFileName, StringComparison.OrdinalIgnoreCase))
        {
            string candidate = Path.Combine(Path.GetDirectoryName(sourcePath)!, ClientDatabaseFileName);
            if (File.Exists(candidate))
                siblingClients = candidate;
        }

        return (true, "", sourcePath, siblingClients);
    }

    private int GetNextIteration(string reason)
    {
        if (!Directory.Exists(BackupFolder))
            return 1;

        int iteration = 1;
        var entries = Directory.GetFileSystemEntries(BackupFolder, "specter_*", SearchOption.TopDirectoryOnly);
        foreach (string entry in entries)
        {
            string name = Path.GetFileNameWithoutExtension(entry);
            if (!string.Equals(ExtractReasonFromFileName(name), reason, StringComparison.OrdinalIgnoreCase))
                continue;

            string[] parts = name.Split('_');
            if (int.TryParse(parts[^1], out int number))
                iteration = Math.Max(iteration, number + 1);
        }

        return iteration;
    }

    private static string ExtractReasonFromFileName(string fileName)
    {
        string name = Path.GetFileNameWithoutExtension(fileName);
        string[] parts = name.Split('_');
        if (parts.Length < 2)
            return "unknown";

        return parts[1].Equals("backup", StringComparison.OrdinalIgnoreCase)
            ? "manual"
            : parts[1].ToLowerInvariant();
    }

    private static string NormalizeReason(string reason)
    {
        string normalized = new(reason
            .Where(character => char.IsLetterOrDigit(character))
            .ToArray());
        return string.IsNullOrEmpty(normalized) ? "auto" : normalized.ToLowerInvariant();
    }

    private static bool TryExtractDate(string name, out DateTime date)
    {
        string fileName = Path.GetFileNameWithoutExtension(name);
        foreach (string part in fileName.Split('_'))
        {
            if (part.Length == 8 && DateTime.TryParseExact(
                    part,
                    "yyyyMMdd",
                    null,
                    System.Globalization.DateTimeStyles.None,
                    out date))
            {
                return true;
            }
        }

        date = default;
        return false;
    }

    private bool IsInsideBackupFolder(string fullPath)
    {
        string root = Path.GetFullPath(BackupFolder)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }

    private static long GetDirectorySize(string directory) =>
        Directory.GetFiles(directory, "*", SearchOption.TopDirectoryOnly)
            .Sum(path => new FileInfo(path).Length);

    private static void DeleteDatabaseAndSidecars(string databasePath)
    {
        DeleteIfExists(databasePath);
        DeleteSidecarFiles(databasePath);
    }

    private static void DeleteSidecarFiles(string databasePath)
    {
        DeleteIfExists(databasePath + "-wal");
        DeleteIfExists(databasePath + "-shm");
        DeleteIfExists(databasePath + "-journal");
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}

public class BackupFileInfo
{
    public string FilePath { get; set; } = "";
    public string FileName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public long SizeBytes { get; set; }
    public string Reason { get; set; } = "";
    public bool IsBackupSet { get; set; }
    public bool HasClientDatabase { get; set; }

    public string SizeDisplay
    {
        get
        {
            if (SizeBytes < 1024)
                return $"{SizeBytes} B";
            if (SizeBytes < 1024 * 1024)
                return $"{SizeBytes / 1024.0:F1} KB";
            return $"{SizeBytes / (1024.0 * 1024.0):F1} MB";
        }
    }

    public string ReasonDisplay => AppStrings.BackupReason(Reason);

    public bool IsDbFile => IsBackupSet || FilePath.EndsWith(".db", StringComparison.OrdinalIgnoreCase);
    public bool IsJsonFile => FilePath.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
}
