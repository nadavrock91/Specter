using Specter.Services;

namespace Specter.Views;

// The Sync page and toolbar use the same confirmation and result handling.
public static class SyncFlow
{
    private static int _activeDownloads;
    public static bool IsDownloading => Volatile.Read(ref _activeDownloads) > 0;
    public static async Task<bool> UploadAsync(Page page, SyncService sync)
    {
        DiagnosticLog.Write($"Sync Upload tapped page={DiagnosticLog.PageName(page)}");
        try
        {
            try { await sync.UploadAsync(); }
            catch (SyncGuardException exception) when (exception.Kind == SyncGuardKind.ServerChanged)
            {
                bool overwrite = await page.DisplayAlert(AppStrings.SyncTitle,
                    AppStrings.SyncServerChanged, AppStrings.SyncOverwriteAnyway, AppStrings.Cancel);
                if (!overwrite)
                {
                    DiagnosticLog.Write($"Sync Upload result page={DiagnosticLog.PageName(page)} cancelled=server conflict");
                    return false;
                }
                await sync.UploadAsync(overwriteServer: true);
            }
            await page.DisplayAlert(AppStrings.SyncTitle, AppStrings.SyncUploadComplete, AppStrings.Ok);
            DiagnosticLog.Write($"Sync Upload result page={DiagnosticLog.PageName(page)} success=true");
            return true;
        }
        catch (Exception exception)
        {
            DiagnosticLog.Write($"Sync Upload result page={DiagnosticLog.PageName(page)} success=false exception={exception.GetType().FullName} message={exception.Message} HResult=0x{exception.HResult:X8}");
            System.Diagnostics.Debug.WriteLine($"[Sync.Upload] {exception}");
            await page.DisplayAlert(AppStrings.Error, AppStrings.SyncFailed(exception.Message), AppStrings.Ok);
            return false;
        }
    }

    public static async Task<bool> DownloadAsync(LocalizedContentPage page,
        SyncService sync, string databasePassword)
    {
        DiagnosticLog.Write($"Sync Download tapped page={DiagnosticLog.PageName(page)}");
        Interlocked.Increment(ref _activeDownloads);
        try
        {
            try { await sync.DownloadAsync(databasePassword); }
            catch (SyncGuardException exception) when (exception.Kind == SyncGuardKind.LocalChanges)
            {
                bool discard = await page.DisplayAlert(AppStrings.SyncTitle,
                    AppStrings.SyncLocalChanges, AppStrings.SyncDiscardAndDownload, AppStrings.Cancel);
                if (!discard)
                {
                    DiagnosticLog.Write($"Sync Download result page={DiagnosticLog.PageName(page)} cancelled=local changes");
                    return false;
                }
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
            DiagnosticLog.Write($"Sync Download result page={DiagnosticLog.PageName(page)} success=true");
            return true;
        }
        catch (Exception exception)
        {
            DiagnosticLog.Write($"Sync Download result page={DiagnosticLog.PageName(page)} success=false exception={exception.GetType().FullName} message={exception.Message} HResult=0x{exception.HResult:X8}");
            System.Diagnostics.Debug.WriteLine($"[Sync.Download] {exception}");
            await page.DisplayAlert(AppStrings.Error, AppStrings.SyncFailed(exception.Message), AppStrings.Ok);
            return false;
        }
        finally { Interlocked.Decrement(ref _activeDownloads); }
    }
}
