using System.IO.Compression;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SQLite;

namespace Specter.Services;

public enum SyncGuardKind { ServerChanged, LocalChanges }

public sealed class SyncGuardException : InvalidOperationException
{
    public SyncGuardKind Kind { get; }
    public SyncGuardException(SyncGuardKind kind) : base(kind == SyncGuardKind.ServerChanged
        ? AppStrings.SyncServerChanged : AppStrings.SyncLocalChanges)
    {
        Kind = kind;
    }
}

public sealed class SyncService
{
    private const int FormatVersion = 1;
    private const int SchemaVersion = 13;
    private const long MaxBundleBytes = 512L * 1024 * 1024;
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };
    private readonly SyncConfigurationService _mode;
    private readonly DatabaseService _accounts;
    private readonly ClientDatabaseService _clients;
    private readonly ISpecterDataPathProvider _paths;
    private readonly UploadLockService _uploadLock;
    private readonly SemaphoreSlim _operation = new(1, 1);
    public bool LastDownloadHadOlderSchema { get; private set; }
    public bool LastCompanionRestartFailed { get; private set; }

    private sealed record ServerInfo(bool Exists, long Size, long? LastModified);

    public SyncService(SyncConfigurationService mode, DatabaseService accounts,
        ClientDatabaseService clients, ISpecterDataPathProvider paths,
        UploadLockService uploadLock)
    {
        _mode = mode;
        _accounts = accounts;
        _clients = clients;
        _paths = paths;
        _uploadLock = uploadLock;
    }

    private sealed record Manifest(int FormatVersion, int SchemaVersion,
        DateTime CreatedAtUtc, string AccountSha256, string ClientsSha256);

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void RequireHttps(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException(AppStrings.SyncHttpsRequired);
    }

    private async Task<HttpRequestMessage> RequestAsync(HttpMethod method, string? action = null)
    {
        string url = _mode.ServerUrl;
        RequireHttps(url);
        var (username, hash) = await _mode.GetCredentialsAsync();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(hash))
            throw new InvalidOperationException(AppStrings.SyncCredentialsRequired);
        var separator = url.Contains('?') ? "&" : "?";
        var request = new HttpRequestMessage(method,
            action == null ? url : url + separator + "action=" + action);
        request.Headers.TryAddWithoutValidation("X-Auth", username + ":" + hash);
        return request;
    }

    private async Task<ServerInfo> GetServerInfoAsync()
    {
        using var request = await RequestAsync(HttpMethod.Get, "info");
        using var response = await Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(AppStrings.SyncHttpError((int)response.StatusCode));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        bool exists = root.GetProperty("exists").GetBoolean();
        long size = root.GetProperty("size").GetInt64();
        long? modified = root.GetProperty("last_modified").ValueKind == JsonValueKind.Null
            ? null : root.GetProperty("last_modified").GetInt64();
        return new ServerInfo(exists, size, modified);
    }

    private async Task<bool> HasLocalChangesAsync()
    {
        if (!File.Exists(_accounts.DatabasePath) && !File.Exists(_clients.DatabasePath))
            return false;
        var checkpoint = await _mode.GetCheckpointAsync();
        if (checkpoint == null || !_accounts.HasPassword || !_clients.HasPassword)
            return true;
        try
        {
            var account = await _accounts.GetConnectionAsync();
            var clients = await _clients.GetConnectionAsync();
            return await SyncChangeTracker.ReadAsync(account) != checkpoint.AccountChangeCounter ||
                   await SyncChangeTracker.ReadAsync(clients) != checkpoint.ClientChangeCounter;
        }
        catch { return true; } // An unreadable local state must never be discarded without a warning.
    }

    private async Task<(long Accounts, long Clients)?> ReadLocalCountersAsync()
    {
        if (!File.Exists(_accounts.DatabasePath) || !File.Exists(_clients.DatabasePath) ||
            !_accounts.HasPassword || !_clients.HasPassword) return null;
        var account = await _accounts.GetConnectionAsync();
        var clients = await _clients.GetConnectionAsync();
        return (await SyncChangeTracker.ReadAsync(account),
            await SyncChangeTracker.ReadAsync(clients));
    }

    public async Task RegisterAsync(string username, string password)
    {
        RequireHttps(_mode.ServerUrl);
        username = username.Trim().ToLowerInvariant();
        string hash = SyncConfigurationService.HashForTransport(password);
        using var request = new HttpRequestMessage(HttpMethod.Post,
            _mode.ServerUrl + (_mode.ServerUrl.Contains('?') ? "&" : "?") + "action=register");
        request.Content = new StringContent(JsonSerializer.Serialize(new { username, hash }),
            Encoding.UTF8, "application/json");
        using var response = await Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException((int)response.StatusCode == 409
                ? AppStrings.SyncAccountExists : AppStrings.SyncHttpError((int)response.StatusCode));
        await _mode.RestoreCredentialsAsync(username, hash);
    }

    public async Task UploadAsync(bool overwriteServer = false)
    {
        string uploadId = Guid.NewGuid().ToString("N");
        DiagnosticLog.Write($"Sync upload begin id={uploadId} overwriteServer={overwriteServer}");
        await _operation.WaitAsync();
        string work = Path.Combine(_paths.DataDirectory, ".sync_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(work);
            string password = _accounts.GetDbPassword() ??
                throw new InvalidOperationException(AppStrings.SyncLoginRequired);
            if (!File.Exists(_accounts.DatabasePath) || !File.Exists(_clients.DatabasePath))
                throw new FileNotFoundException(AppStrings.SyncBothDatabasesRequired);
            var accountConnection = await _accounts.GetConnectionAsync();
            var clientConnection = await _clients.GetConnectionAsync();
            long accountChangeCounter;
            long clientChangeCounter;

            // Both write locks are held while the two SQLCipher exports run. Writers
            // in SpecterTools use the same files and wait for these locks.
            using var accountLock = OpenWriteLock(_accounts.DatabasePath, password);
            using var clientLock = OpenWriteLock(_clients.DatabasePath, password);
            accountLock.Execute("BEGIN IMMEDIATE");
            try
            {
                clientLock.Execute("BEGIN IMMEDIATE");
                try
                {
                    await _accounts.BackupToAsync(Path.Combine(work, "specter.db"));
                    await _clients.BackupToAsync(Path.Combine(work, "specter_clients.db"));
                    accountChangeCounter = await SyncChangeTracker.ReadAsync(accountConnection);
                    clientChangeCounter = await SyncChangeTracker.ReadAsync(clientConnection);
                }
                finally { clientLock.Execute("ROLLBACK"); }
            }
            finally { accountLock.Execute("ROLLBACK"); }

            var manifest = new Manifest(FormatVersion, SchemaVersion, DateTime.UtcNow,
                Hash(Path.Combine(work, "specter.db")),
                Hash(Path.Combine(work, "specter_clients.db")));
            await File.WriteAllTextAsync(Path.Combine(work, "manifest.json"),
                JsonSerializer.Serialize(manifest));
            string bundle = Path.Combine(work, "specter-sync.zip");
            using (var zip = ZipFile.Open(bundle, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(Path.Combine(work, "specter.db"), "specter.db");
                zip.CreateEntryFromFile(Path.Combine(work, "specter_clients.db"), "specter_clients.db");
                zip.CreateEntryFromFile(Path.Combine(work, "manifest.json"), "manifest.json");
            }
            if (new FileInfo(bundle).Length > MaxBundleBytes)
                throw new InvalidOperationException(AppStrings.SyncBundleTooLarge);
            var info = await GetServerInfoAsync();
            var checkpoint = await _mode.GetCheckpointAsync();
            if (!overwriteServer && info.Exists &&
                (checkpoint == null || !info.LastModified.HasValue ||
                 info.LastModified.Value > checkpoint.ServerModifiedUnixSeconds ||
                 (info.LastModified.Value == checkpoint.ServerModifiedUnixSeconds &&
                  info.Size != checkpoint.ServerSize)))
                throw new SyncGuardException(SyncGuardKind.ServerChanged);
            using var request = await RequestAsync(HttpMethod.Post);
            request.Content = new StreamContent(File.OpenRead(bundle));
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            using var response = await Http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(AppStrings.SyncHttpError((int)response.StatusCode));
            using var uploadJson = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            long modified = uploadJson.RootElement.GetProperty("last_modified").GetInt64();
            long size = uploadJson.RootElement.GetProperty("size").GetInt64();
            await _mode.SaveCheckpointAsync(new SyncCheckpoint(modified, size,
                accountChangeCounter, clientChangeCounter));
            _mode.LastUploadUtc = DateTime.UtcNow;
            bool lockAfterUpload = _mode.LockAfterUpload;
            if (lockAfterUpload)
                _uploadLock.SetLocked(true, $"upload id={uploadId} overwriteServer={overwriteServer}");
            DiagnosticLog.Write($"Sync upload completed id={uploadId} lockAfterUpload={lockAfterUpload}");
        }
        finally
        {
            if (Directory.Exists(work)) Directory.Delete(work, true);
            _operation.Release();
        }
    }

    public async Task DownloadAsync(string databasePassword, bool discardLocalChanges = false)
    {
        await _operation.WaitAsync();
        IReadOnlyList<string> companionPaths = [];
        LastCompanionRestartFailed = false;
        string work = Path.Combine(_paths.DataDirectory, ".sync_" + Guid.NewGuid().ToString("N"));
        try
        {
            if (!discardLocalChanges && await HasLocalChangesAsync())
                throw new SyncGuardException(SyncGuardKind.LocalChanges);
            var startingCounters = await ReadLocalCountersAsync();
            Directory.CreateDirectory(work);
            using var request = await RequestAsync(HttpMethod.Get);
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(AppStrings.SyncHttpError((int)response.StatusCode));
            long modified = response.Content.Headers.LastModified?.ToUnixTimeSeconds()
                ?? throw new InvalidDataException(AppStrings.SyncMissingServerVersion);
            string bundle = Path.Combine(work, "download.zip");
            await using (var output = File.Create(bundle))
            await using (var source = await response.Content.ReadAsStreamAsync())
            {
                var buffer = new byte[81920];
                long total = 0;
                int count;
                while ((count = await source.ReadAsync(buffer)) > 0)
                {
                    total += count;
                    if (total > MaxBundleBytes)
                        throw new InvalidOperationException(AppStrings.SyncBundleTooLarge);
                    await output.WriteAsync(buffer.AsMemory(0, count));
                }
            }
            using (var zip = ZipFile.OpenRead(bundle))
            {
                long extractedBytes = 0;
                foreach (string name in new[] { "specter.db", "specter_clients.db", "manifest.json" })
                {
                    var entry = zip.GetEntry(name) ?? throw new InvalidDataException(AppStrings.SyncInvalidBundle);
                    extractedBytes += entry.Length;
                    if (entry.Length < 0 || extractedBytes > MaxBundleBytes)
                        throw new InvalidDataException(AppStrings.SyncBundleTooLarge);
                    entry.ExtractToFile(Path.Combine(work, name));
                }
            }
            var manifest = JsonSerializer.Deserialize<Manifest>(
                await File.ReadAllTextAsync(Path.Combine(work, "manifest.json")));
            if (manifest == null || manifest.FormatVersion != FormatVersion ||
                manifest.SchemaVersion > SchemaVersion ||
                !string.Equals(manifest.AccountSha256, Hash(Path.Combine(work, "specter.db")), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(manifest.ClientsSha256, Hash(Path.Combine(work, "specter_clients.db")), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(AppStrings.SyncInvalidBundle);

            // Validate the encrypted files before touching the installed pair.
            if (!await SQLiteConnectionSetup.CheckPasswordAsync(Path.Combine(work, "specter.db"), databasePassword, true) ||
                !await SQLiteConnectionSetup.CheckPasswordAsync(Path.Combine(work, "specter_clients.db"), databasePassword, true))
                throw new InvalidDataException(AppStrings.SyncWrongDatabasePassword);
            var (accountCounter, clientCounter, oldSchema) = await InspectStagedAsync(
                Path.Combine(work, "specter.db"),
                Path.Combine(work, "specter_clients.db"), databasePassword);
            if (!discardLocalChanges && await HasLocalChangesAsync())
                throw new SyncGuardException(SyncGuardKind.LocalChanges);
            if (startingCounters.HasValue &&
                startingCounters.Value != await ReadLocalCountersAsync())
                throw new SyncGuardException(SyncGuardKind.LocalChanges);
            companionPaths = await SpecterToolsDownloadCoordinator.CloseForReplacementAsync();
            await InstallPairAsync(work, databasePassword);
            LastDownloadHadOlderSchema = oldSchema || manifest.SchemaVersion < SchemaVersion;
            await _mode.SaveCheckpointAsync(new SyncCheckpoint(modified,
                new FileInfo(bundle).Length, accountCounter, clientCounter));
            _mode.LastDownloadUtc = DateTime.UtcNow;
            _uploadLock.SetLocked(false, "successful download");
        }
        finally
        {
            LastCompanionRestartFailed = !SpecterToolsDownloadCoordinator.Restart(companionPaths);
            if (Directory.Exists(work)) Directory.Delete(work, true);
            _operation.Release();
        }
    }

    private static SQLiteConnection OpenWriteLock(string path, string password)
    {
        var connection = new SQLiteConnection(new SQLiteConnectionString(path,
            storeDateTimeAsTicks: false, key: password));
        connection.ExecuteScalar<int>("PRAGMA busy_timeout=10000");
        return connection;
    }

    private static async Task<(long AccountCounter, long ClientCounter, bool OldSchema)> InspectStagedAsync(
        string accountPath, string clientsPath, string password)
    {
        var accounts = new SQLiteAsyncConnection(new SQLiteConnectionString(accountPath,
            SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.FullMutex,
            storeDateTimeAsTicks: false, key: password));
        var clients = new SQLiteAsyncConnection(new SQLiteConnectionString(clientsPath,
            SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.FullMutex,
            storeDateTimeAsTicks: false, key: password));
        try
        {
            bool oldSchema = false;
            try
            {
                await DatabaseService.VerifySnapshotSchemaAsync(accounts);
                await ClientDatabaseService.VerifySnapshotSchemaAsync(clients);
            }
            catch (InvalidOperationException) { oldSchema = true; }
            return (await SyncChangeTracker.ReadIfPresentAsync(accounts),
                await SyncChangeTracker.ReadIfPresentAsync(clients), oldSchema);
        }
        finally
        {
            await accounts.CloseAsync();
            await clients.CloseAsync();
        }
    }

    private async Task InstallPairAsync(string work, string databasePassword)
    {
        string? oldPassword = _accounts.GetDbPassword();
        string oldAccounts = Path.Combine(work, "old-specter.db");
        string oldClients = Path.Combine(work, "old-specter_clients.db");
        bool hadAccounts = File.Exists(_accounts.DatabasePath);
        bool hadClients = File.Exists(_clients.DatabasePath);
        await _accounts.CloseConnectionAsync();
        await _clients.CloseConnectionAsync();
        try
        {
            EnsureFilesReplaceable();
            if (hadAccounts) File.Copy(_accounts.DatabasePath, oldAccounts);
            if (hadClients) File.Copy(_clients.DatabasePath, oldClients);
            foreach (string suffix in new[] { "-wal", "-shm" })
            {
                if (File.Exists(_accounts.DatabasePath + suffix))
                    File.Copy(_accounts.DatabasePath + suffix, oldAccounts + suffix);
                if (File.Exists(_clients.DatabasePath + suffix))
                    File.Copy(_clients.DatabasePath + suffix, oldClients + suffix);
            }
        }
        catch
        {
            if (oldPassword != null)
            {
                try
                {
                    await _accounts.GetConnectionAsync();
                    await _clients.GetConnectionAsync();
                }
                catch (Exception reopenException)
                {
                    System.Diagnostics.Debug.WriteLine($"[Sync.ReopenAfterAbort] {reopenException}");
                }
            }
            throw;
        }
        try
        {
            DeleteSidecars(_accounts.DatabasePath);
            DeleteSidecars(_clients.DatabasePath);
            File.Copy(Path.Combine(work, "specter.db"), _accounts.DatabasePath, true);
            File.Copy(Path.Combine(work, "specter_clients.db"), _clients.DatabasePath, true);
            _accounts.SetPassword(databasePassword);
            _clients.SetPassword(databasePassword);
            await _accounts.GetConnectionAsync();
            await _clients.GetConnectionAsync();
        }
        catch
        {
            await _accounts.CloseConnectionAsync();
            await _clients.CloseConnectionAsync();
            if (hadAccounts) File.Copy(oldAccounts, _accounts.DatabasePath, true);
            else if (File.Exists(_accounts.DatabasePath)) File.Delete(_accounts.DatabasePath);
            if (hadClients) File.Copy(oldClients, _clients.DatabasePath, true);
            else if (File.Exists(_clients.DatabasePath)) File.Delete(_clients.DatabasePath);
            foreach (string suffix in new[] { "-wal", "-shm" })
            {
                if (File.Exists(oldAccounts + suffix))
                    File.Copy(oldAccounts + suffix, _accounts.DatabasePath + suffix, true);
                if (File.Exists(oldClients + suffix))
                    File.Copy(oldClients + suffix, _clients.DatabasePath + suffix, true);
            }
            if (oldPassword != null)
            {
                _accounts.SetPassword(oldPassword);
                _clients.SetPassword(oldPassword);
            }
            else
            {
                await _accounts.CloseConnectionAndClearPasswordAsync();
                await _clients.CloseAndClearAsync();
            }
            throw;
        }
    }

    private void EnsureFilesReplaceable()
    {
#if WINDOWS
        try
        {
            foreach (string path in new[] { _accounts.DatabasePath, _clients.DatabasePath })
            foreach (string suffix in new[] { "", "-wal", "-shm" })
            {
                string file = path + suffix;
                if (!File.Exists(file)) continue;
                using var handle = File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
        }
        catch (IOException exception)
        {
            throw new IOException(AppStrings.SyncCloseSpecterTools, exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new IOException(AppStrings.SyncCloseSpecterTools, exception);
        }
#endif
    }

    private static void DeleteSidecars(string path)
    {
        foreach (string suffix in new[] { "-wal", "-shm" })
            if (File.Exists(path + suffix)) File.Delete(path + suffix);
    }
}
