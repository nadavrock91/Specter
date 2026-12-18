using Specter.Services;

namespace Specter.Views;

// The Sync page and toolbar use the same confirmation and result handling.
public static class SyncFlow
{
    private static int _activeDownloads;
    public static bool IsDownloading => Volatile.Read(ref _activeDownloads) > 0;
    public static async Task<bool> UploadAsync(Page page, SyncService sync)
    {
        try
        {
            try { await sync.UploadAsync(); }
            catch (SyncGuardException exception) when (exception.Kind == SyncGuardKind.ServerChanged)
            {
                bool overwrite = await page.DisplayAlert(AppStrings.SyncTitle,
                    AppStrings.SyncServerChanged, AppStrings.SyncOverwriteAnyway, AppStrings.Cancel);
                if (!overwrite) return false;
                await sync.UploadAsync(overwriteServer: true);
            }
            await page.DisplayAlert(AppStrings.SyncTitle, AppStrings.SyncUploadComplete, AppStrings.Ok);
            return true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Sync.Upload] {exception}");
            await page.DisplayAlert(AppStrings.Error, AppStrings.SyncFailed(exception.Message), AppStrings.Ok);
            return false;
        }
    }

    public static async Task<bool> DownloadAsync(LocalizedContentPage page,
        SyncService sync, string databasePassword)
    {
        Interlocked.Increment(ref _activeDownloads);
        try
        {
            try { await sync.DownloadAsync(databasePassword); }
            catch (SyncGuardException exception) when (exception.Kind == SyncGuardKind.LocalChanges)
            {
                bool discard = await page.DisplayAlert(AppStrings.SyncTitle,
                    AppStrings.SyncLocalChanges, AppStrings.SyncDiscardAndDownload, AppStrings.Cancel);
                if (!discard) return false;
                await sync.DownloadAsync(databasePassword, discardLocalChanges: true);
            }
            AppToolbarConfiguration.NotifyReload();
            await LeadSetupSettingsService.ReloadAsync();
            await page.RefreshAfterSyncAsync();
            await page.DisplayAlert(AppStrings.SyncTitle,
                sync.LastCompanionRestartFailed
                    ? AppStrings.SyncRestartSpecterToolsManually
                    : sync.LastDownloadHadOlderSchema
                    ? AppStrings.SyncOlderSchemaUpgraded
                    : AppStrings.SyncDownloadComplete, AppStrings.Ok);
            return true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Sync.Download] {exception}");
            await page.DisplayAlert(AppStrings.Error, AppStrings.SyncFailed(exception.Message), AppStrings.Ok);
            return false;
        }
        finally { Interlocked.Decrement(ref _activeDownloads); }
    }
}
