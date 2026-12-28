using Specter.Services;
using Specter.Models;

namespace Specter.Tests;

internal sealed class TestDatabase : IAsyncDisposable
{
    private sealed class TestPaths(string directory) : ISpecterDataPathProvider
    {
        public string DataDirectory => directory;
        public bool AllowDatabaseCreation => true;
    }

    private sealed class NoLegacySettings : ILegacyLeadSettingsSource
    {
        public LegacyLeadSettingsImport? Capture() => null;
    }

    private readonly string _directory;
    private readonly UploadLockService _uploadLock;
    public const string Username = "test-user";
    public const string Password = "test-only-sqlcipher-password";
    public ClientDatabaseService Clients { get; }
    public PointsService Points { get; }
    public SalesService Sales { get; }

    public TestDatabase()
    {
        SQLitePCL.Batteries_V2.Init();
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
        _directory = Path.GetFullPath(Path.Combine(temp, "specter-tests-" + Guid.NewGuid().ToString("N")));
        if (Path.GetDirectoryName(_directory) != temp)
            throw new InvalidOperationException("Test database path escaped the temp directory.");
        Directory.CreateDirectory(_directory);
        var paths = new TestPaths(_directory);
        _uploadLock = new UploadLockService(paths, _ => { });
        Points = new PointsService(_uploadLock, action => action());
        Clients = new ClientDatabaseService(Points, paths, _uploadLock);
        Clients.SetPassword(Password);
        Sales = new SalesService(Clients);
    }

    public string DatabasePath => Clients.DatabasePath;

    public async Task InitializeLeadSettingsAsync(bool expiryEnabled, int expiryDays = 30)
    {
        var connection = await Clients.GetConnectionAsync();
        await connection.InsertAsync(new LeadSetupSettings
        {
            Username = Username, ExpiryEnabled = expiryEnabled, ExpiryDays = expiryDays
        });
        await LeadSetupSettingsService.InitializeAsync(Clients, Username,
            new NoLegacySettings(), [Username]);
    }

    public async ValueTask DisposeAsync()
    {
        LeadSetupSettingsService.Reset();
        await Clients.CloseAndClearAsync();
        _uploadLock.Dispose();
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
