using Specter.Models;
using SQLite;

namespace Specter.Services;

public class DatabaseService
{
    private readonly ISpecterDataPathProvider _paths;
    private readonly IDeviceAccessPolicy _deviceAccess;
    private SQLiteAsyncConnection? _db;
    private ISQLiteAsyncConnection? _guardedReadOnlyDb;
    private string? _dbPassword;
    private static readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _isInitialized;

    public DatabaseService(ISpecterDataPathProvider paths, IDeviceAccessPolicy deviceAccess)
    {
        _paths = paths;
        _deviceAccess = deviceAccess;
    }

    public string DatabasePath => Path.Combine(_paths.DataDirectory, "specter.db");

    public bool HasPassword => !string.IsNullOrEmpty(_dbPassword);
    public bool IsReadOnly => _deviceAccess.IsReadOnly;
    public bool NeedsFreshSync { get; private set; }

    public void SetPassword(string password)
    {
        _dbPassword = password;
    }

    public string? GetDbPassword() => _dbPassword;

    public async Task<bool> TryOpenWithPasswordAsync(string password)
    {
        if (!File.Exists(DatabasePath))
        {
            if (_paths.AllowDatabaseCreation && !IsReadOnly)
                return true;

            var exception = new FileNotFoundException(
                AppStrings.AccountDatabaseNotFound,
                DatabasePath);
            System.Diagnostics.Debug.WriteLine(
                $"[Database.PasswordCheck] specter.db: {exception.Message}");
            throw new DatabaseAccessException(exception.Message, exception);
        }

        return await SQLiteConnectionSetup.CheckPasswordAsync(
            DatabasePath,
            password,
            IsReadOnly);
    }

    public async Task CloseConnectionAndClearPasswordAsync()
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
            _guardedReadOnlyDb = null;
        }

        _isInitialized = false;
    }

    public async Task<ISQLiteAsyncConnection> GetConnectionAsync()
    {
        if (!_isInitialized)
            await InitAsync();

        return IsReadOnly
            ? _guardedReadOnlyDb ??= new ReadOnlySQLiteAsyncConnection(_db!)
            : _db!;
    }

    public async Task InitAsync()
    {
        if (_isInitialized && _db != null)
            return;

        if (string.IsNullOrEmpty(_dbPassword))
            throw new InvalidOperationException(
                "Database password not set. Call SetPassword() before opening the database.");

        if ((IsReadOnly || !_paths.AllowDatabaseCreation) && !File.Exists(DatabasePath))
            throw new FileNotFoundException("The account database was not found.", DatabasePath);

        await _initLock.WaitAsync();
        try
        {
            if (_isInitialized && _db != null)
                return;

            var options = IsReadOnly
                ? new SQLiteConnectionString(DatabasePath,
                    SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.FullMutex,
                    storeDateTimeAsTicks: false, key: _dbPassword)
                : new SQLiteConnectionString(DatabasePath,
                    storeDateTimeAsTicks: false, key: _dbPassword);
            _db = new SQLiteAsyncConnection(options);
            if (IsReadOnly)
            {
                await VerifySnapshotSchemaAsync();
                _isInitialized = true;
                return;
            }
            NeedsFreshSync = false;
            await SQLiteConnectionSetup.ConfigureAsync(_db);
            await _db.RunInTransactionAsync(database =>
            {
                database.CreateTable<User>();
                var columns = database.GetTableInfo("users");
                if (!columns.Any(column => column.Name == nameof(User.PasswordHash)))
                    database.Execute("ALTER TABLE users ADD COLUMN PasswordHash BLOB");
                if (!columns.Any(column => column.Name == nameof(User.PasswordSalt)))
                    database.Execute("ALTER TABLE users ADD COLUMN PasswordSalt BLOB");
                if (!columns.Any(column => column.Name == nameof(User.DisplayName)))
                    database.Execute("ALTER TABLE users ADD COLUMN DisplayName TEXT NOT NULL DEFAULT ''");
                if (!columns.Any(column => column.Name == nameof(User.CreatedAt)))
                    database.Execute("ALTER TABLE users ADD COLUMN CreatedAt TEXT");
            });
            _isInitialized = true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[Database.Initialize] specter.db: " +
                $"{exception.GetType().FullName}: {exception.Message}");
            if (_db != null)
            {
                try { await _db.CloseAsync(); }
                catch (Exception closeException)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[Database.Initialize.Close] specter.db: " +
                        $"{closeException.GetType().FullName}: {closeException.Message}");
                }
            }
            _db = null;
            _guardedReadOnlyDb = null;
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

    public async Task EnsureTableAsync<T>() where T : new()
    {
        await InitAsync();
        if (IsReadOnly) return;
        await _db!.CreateTableAsync<T>();
    }

    private async Task VerifySnapshotSchemaAsync()
    {
        try { await VerifySnapshotSchemaAsync(_db!); NeedsFreshSync = false; }
        catch { NeedsFreshSync = true; throw; }
    }

    internal static async Task VerifySnapshotSchemaAsync(SQLiteAsyncConnection connection)
    {
        var mapping = await connection.GetMappingAsync<User>();
        var columns = await connection.GetTableInfoAsync(mapping.TableName);
        var names = columns.Select(column => column.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (columns.Count == 0 || mapping.Columns.Any(column => !names.Contains(column.Name)))
        {
            throw new InvalidOperationException(AppStrings.FreshSyncNeeded);
        }
    }

    public async Task BackupToAsync(string destinationPath)
    {
        if (IsReadOnly) throw new ReadOnlyDatabaseException();
        var connection = (SQLiteAsyncConnection)await GetConnectionAsync();
        await EncryptedDatabaseBackup.CreateAsync(
            connection,
            destinationPath,
            _dbPassword ?? throw new InvalidOperationException("Database password not set."));
    }
}
