using Specter.Helpers;
using Specter.Models;

namespace Specter.Services;

public enum LoginFailureKind
{
    None,
    InvalidCredentials,
    WrongDatabasePassword
}

public class AuthService
{
    public const string SessionUserKey = "specter_session_user";
    public const string SessionPasswordKey = "specter_session_password";

    private readonly DatabaseService _db;
    private readonly ClientDatabaseService _clientDb;
    private readonly ILegacyLeadSettingsSource _legacyLeadSettings;
    private User? _currentUser;
    private string _lastRegisterError = "";

    public AuthService(DatabaseService db, ClientDatabaseService clientDb,
        ILegacyLeadSettingsSource legacyLeadSettings)
    {
        _db = db;
        _clientDb = clientDb;
        _legacyLeadSettings = legacyLeadSettings;
    }

    public User? CurrentUser => _currentUser;
    public bool IsLoggedIn => _currentUser != null;
    public string CurrentUsername => _currentUser?.Username ?? "";
    public string LastRegisterError => _lastRegisterError;
    public LoginFailureKind LastLoginFailure { get; private set; }

    public async Task<bool> RegisterAsync(string username, string password)
    {
        _lastRegisterError = "";
        username = username?.Trim().ToLowerInvariant() ?? "";

        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
        {
            _lastRegisterError = AppStrings.UsernameTooShort;
            return false;
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
        {
            _lastRegisterError = AppStrings.PasswordTooShort;
            return false;
        }

        if (_db.HasPassword && _db.GetDbPassword() != password)
            await _db.CloseConnectionAndClearPasswordAsync();

        if (File.Exists(_db.DatabasePath) &&
            !await _db.TryOpenWithPasswordAsync(password))
        {
            _lastRegisterError =
                AppStrings.DatabasePasswordMismatch;
            return false;
        }

        _db.SetPassword(password);
        _clientDb.SetPassword(password);

        var conn = await _db.GetConnectionAsync();
        var existing = await conn.Table<User>()
            .Where(user => user.Username == username)
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            _lastRegisterError = AppStrings.UsernameExists;
            return false;
        }

        var (hash, salt) = PasswordHasher.HashPassword(password);
        var user = new User
        {
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            DisplayName = username,
            CreatedAt = DateTime.UtcNow
        };

        await conn.InsertAsync(user);
        return true;
    }

    public async Task<bool> LoginAsync(string username, string password)
    {
        LastLoginFailure = LoginFailureKind.None;
        username = username?.Trim().ToLowerInvariant() ?? "";

        if (_db.HasPassword && _db.GetDbPassword() != password)
            await _db.CloseConnectionAndClearPasswordAsync();

        bool canOpen = await _db.TryOpenWithPasswordAsync(password);
        if (!canOpen)
        {
            LastLoginFailure = LoginFailureKind.WrongDatabasePassword;
            return false;
        }

        _db.SetPassword(password);
        _clientDb.SetPassword(password);

        var conn = await _db.GetConnectionAsync();
        var user = await conn.Table<User>()
            .Where(candidate => candidate.Username == username)
            .FirstOrDefaultAsync();

        if (user?.PasswordHash is not { Length: > 0 } hash ||
            user.PasswordSalt is not { Length: > 0 } salt ||
            !PasswordHasher.Verify(password, salt, hash))
        {
            await _db.CloseConnectionAndClearPasswordAsync();
            LastLoginFailure = LoginFailureKind.InvalidCredentials;
            return false;
        }

        try
        {
            if (!await _clientDb.TryOpenWithPasswordAsync(password))
            {
                await _db.CloseConnectionAndClearPasswordAsync();
                await _clientDb.CloseAndClearAsync();
                LastLoginFailure = LoginFailureKind.WrongDatabasePassword;
                return false;
            }

            await _clientDb.GetConnectionAsync();
            var accountUsernames = (await conn.Table<User>().ToListAsync())
                .Select(account => account.Username).ToList();
            await LeadSetupSettingsService.InitializeAsync(_clientDb, username,
                _legacyLeadSettings, accountUsernames);
        }
        catch
        {
            await _db.CloseConnectionAndClearPasswordAsync();
            await _clientDb.CloseAndClearAsync();
            throw;
        }

        _currentUser = user;
        await SecureStorage.SetAsync(SessionUserKey, username);
        await SecureStorage.SetAsync(SessionPasswordKey, password);
        return true;
    }

    public async Task Logout()
    {
        _currentUser = null;
        LeadSetupSettingsService.Reset();
        SecureStorage.Remove(SessionUserKey);
        SecureStorage.Remove(SessionPasswordKey);
        await _db.CloseConnectionAndClearPasswordAsync();
        await _clientDb.CloseAndClearAsync();
    }

    public async Task<bool> TryRestoreSessionAsync()
    {
        try
        {
            var savedUser = await SecureStorage.GetAsync(SessionUserKey);
            var savedPassword = await SecureStorage.GetAsync(SessionPasswordKey);

            if (string.IsNullOrEmpty(savedUser) || string.IsNullOrEmpty(savedPassword))
                return false;

            _db.SetPassword(savedPassword);
            _clientDb.SetPassword(savedPassword);

            if (await LoginAsync(savedUser, savedPassword))
                return true;

            await _db.CloseConnectionAndClearPasswordAsync();
            await _clientDb.CloseAndClearAsync();
            if (LastLoginFailure == LoginFailureKind.WrongDatabasePassword)
            {
                SecureStorage.Remove(SessionUserKey);
                SecureStorage.Remove(SessionPasswordKey);
            }
            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[Auth.Restore] Failed: {ex.GetType().FullName}: {ex.Message}");
            await _db.CloseConnectionAndClearPasswordAsync();
            await _clientDb.CloseAndClearAsync();
            throw;
        }
    }
}
