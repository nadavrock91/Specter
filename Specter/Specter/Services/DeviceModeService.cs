using System.Security.Cryptography;
using System.Text;

namespace Specter.Services;

public sealed class DeviceModeService : IDeviceAccessPolicy
{
    public enum Mode { Master, Secondary }

    private const string ModeKey = "specter_device_mode";
    private const string ServerUrlKey = "specter_sync_server_url";
    private const string LastUploadKey = "specter_sync_last_upload_utc";
    private const string LastDownloadKey = "specter_sync_last_download_utc";
    private const string SyncUserKey = "specter_sync_username";
    private const string SyncHashKey = "specter_sync_password_hash";

    public event Action? ModeChanged;

    public Mode CurrentMode => Enum.TryParse<Mode>(Preferences.Get(ModeKey, nameof(Mode.Master)), out var mode)
        ? mode : Mode.Master;

    public bool IsReadOnly => CurrentMode == Mode.Secondary;

    public string ServerUrl
    {
        get => Preferences.Get(ServerUrlKey, "");
        set => Preferences.Set(ServerUrlKey, value?.Trim() ?? "");
    }

    public DateTime? LastUploadUtc
    {
        get => ReadTime(LastUploadKey);
        set => WriteTime(LastUploadKey, value);
    }

    public DateTime? LastDownloadUtc
    {
        get => ReadTime(LastDownloadKey);
        set => WriteTime(LastDownloadKey, value);
    }

    public void SetMode(Mode mode)
    {
        if (CurrentMode == mode) return;
        Preferences.Set(ModeKey, mode.ToString());
        ModeChanged?.Invoke();
    }

    public async Task SaveCredentialsAsync(string username, string password)
    {
        await SecureStorage.SetAsync(SyncUserKey, username.Trim().ToLowerInvariant());
        await SecureStorage.SetAsync(SyncHashKey, HashForTransport(password));
    }

    public async Task<(string Username, string PasswordHash)> GetCredentialsAsync() =>
        (await SecureStorage.GetAsync(SyncUserKey) ?? "",
         await SecureStorage.GetAsync(SyncHashKey) ?? "");

    public async Task RestoreCredentialsAsync(string username, string hash)
    {
        await SecureStorage.SetAsync(SyncUserKey, username);
        await SecureStorage.SetAsync(SyncHashKey, hash);
    }

    public void ClearCredentials()
    {
        SecureStorage.Remove(SyncUserKey);
        SecureStorage.Remove(SyncHashKey);
    }

    public static string HashForTransport(string password)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(
            password, Encoding.UTF8.GetBytes("specter-sync-v1"),
            50_000, HashAlgorithmName.SHA256);
        return Convert.ToBase64String(pbkdf2.GetBytes(32));
    }

    private static DateTime? ReadTime(string key)
    {
        long ticks = Preferences.Get(key, 0L);
        return ticks == 0 ? null : new DateTime(ticks, DateTimeKind.Utc);
    }

    private static void WriteTime(string key, DateTime? value) =>
        Preferences.Set(key, value?.ToUniversalTime().Ticks ?? 0L);
}
