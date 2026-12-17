using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Specter.Services;

public sealed record SyncCheckpoint(long ServerModifiedUnixSeconds, long ServerSize,
    long AccountChangeCounter, long ClientChangeCounter);

public sealed class SyncConfigurationService
{
    private const string ServerUrlKey = "specter_sync_server_url";
    private const string LastUploadKey = "specter_sync_last_upload_utc";
    private const string LastDownloadKey = "specter_sync_last_download_utc";
    private const string SyncUserKey = "specter_sync_username";
    private const string SyncHashKey = "specter_sync_password_hash";
    private const string CheckpointKey = "specter_sync_checkpoint_v2";
    private const string LockAfterUploadKey = "specter_sync_lock_after_upload";
    private sealed record StoredCheckpoint(string Identity, SyncCheckpoint State);

    public string ServerUrl
    {
        get => Preferences.Get(ServerUrlKey, "");
        set => Preferences.Set(ServerUrlKey, value?.Trim() ?? "");
    }

    public bool LockAfterUpload
    {
        get => Preferences.Get(LockAfterUploadKey, false);
        set => Preferences.Set(LockAfterUploadKey, value);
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

    public async Task<SyncCheckpoint?> GetCheckpointAsync()
    {
        string saved = Preferences.Get(CheckpointKey, "");
        if (string.IsNullOrEmpty(saved)) return null;
        try
        {
            var checkpoint = JsonSerializer.Deserialize<StoredCheckpoint>(saved);
            return checkpoint?.Identity == await IdentityAsync() &&
                   checkpoint.State.ServerModifiedUnixSeconds > 0
                ? checkpoint.State : null;
        }
        catch (JsonException) { return null; }
    }

    public async Task SaveCheckpointAsync(SyncCheckpoint checkpoint)
    {
        Preferences.Set(CheckpointKey, JsonSerializer.Serialize(
            new StoredCheckpoint(await IdentityAsync(), checkpoint)));
    }

    private async Task<string> IdentityAsync()
    {
        var (username, _) = await GetCredentialsAsync();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            ServerUrl.TrimEnd('/').ToLowerInvariant() + "\n" + username)));
    }

    public static string HashForTransport(string password)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(password,
            Encoding.UTF8.GetBytes("specter-sync-v1"), 50_000, HashAlgorithmName.SHA256);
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
