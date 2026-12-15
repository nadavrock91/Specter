using Specter.Models;
using SQLite;

namespace Specter.Services;

public class DatabaseService
{
    private readonly ISpecterDataPathProvider _paths;
    private SQLiteAsyncConnection? _db;
    private string? _dbPassword;
    private static readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _isInitialized;

    public DatabaseService(ISpecterDataPathProvider paths)
    {
        _paths = paths;
    }

    public string DatabasePath => Path.Combine(_paths.DataDirectory, "specter.db");

    public bool HasPassword => !string.IsNullOrEmpty(_dbPassword);

    public void SetPassword(string password)
    {
        _dbPassword = password;
    }

    public string? GetDbPassword() => _dbPassword;

    public async Task<bool> TryOpenWithPasswordAsync(string password)
    {
        if (!File.Exists(DatabasePath))
            return _paths.AllowDatabaseCreation;

        try
        {
            var options = new SQLiteConnectionString(
                DatabasePath,
                storeDateTimeAsTicks: false,
                key: password);
            var testConn = new SQLiteAsyncConnection(options);
            await SQLiteConnectionSetup.ConfigureAsync(testConn);
            await testConn.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM sqlite_master");
            await testConn.CloseAsync();
            return true;
        }
        catch
        {
            return false;
        }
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
        }

        _isInitialized = false;
    }

    public async Task<ISQLiteAsyncConnection> GetConnectionAsync()
    {
        if (!_isInitialized)
            await InitAsync();

        return _db!;
    }

    public async Task InitAsync()
    {
        if (_isInitialized && _db != null)
            return;

        if (string.IsNullOrEmpty(_dbPassword))
            throw new InvalidOperationException(
                "Database password not set. Call SetPassword() before opening the database.");

        if (!_paths.AllowDatabaseCreation && !File.Exists(DatabasePath))
            throw new FileNotFoundException("The account database was not found.", DatabasePath);

        await _initLock.WaitAsync();
        try
        {
            if (_isInitialized && _db != null)
                return;

            var options = new SQLiteConnectionString(
                DatabasePath,
                storeDateTimeAsTicks: false,
                key: _dbPassword);
            _db = new SQLiteAsyncConnection(options);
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
        finally
        {
            _initLock.Release();
        }
    }

    public async Task EnsureTableAsync<T>() where T : new()
    {
        await InitAsync();
        await _db!.CreateTableAsync<T>();
    }

    public async Task BackupToAsync(string destinationPath)
    {
        var connection = (SQLiteAsyncConnection)await GetConnectionAsync();
        await EncryptedDatabaseBackup.CreateAsync(
            connection,
            destinationPath,
            _dbPassword ?? throw new InvalidOperationException("Database password not set."));
    }
}
