using Specter.Services;

namespace Specter.Views;

public static class AutoArchiveReviewFlow
{
    private static int _opening;
    private static int _suppressNextAutomaticOpen;

    public static void SuppressNextAutomaticOpen() =>
        Interlocked.Exchange(ref _suppressNextAutomaticOpen, 1);

    public static async Task<bool> TryOpenAsync(Page page, ClientDatabaseService database,
        string username, bool manual = false)
    {
        if (!manual && Interlocked.Exchange(ref _suppressNextAutomaticOpen, 0) == 1)
            return false;
        var services = MauiProgram.AppServices;
        var auth = services?.GetService(typeof(AuthService)) as AuthService;
        var uploadLock = services?.GetService(typeof(UploadLockService)) as UploadLockService;
        if (auth?.IsLoggedIn != true || auth.CurrentUsername != username ||
            uploadLock?.IsLocked != false || SyncFlow.IsDownloading ||
            Shell.Current?.CurrentPage != page ||
            Interlocked.CompareExchange(ref _opening, 1, 0) != 0)
            return false;

        try
        {
            if ((await database.GetAutoArchiveDueLeadsAsync(username)).Count == 0)
                return false;
            await DiagnosticNavigation.PushAsync(page.Navigation, new AutoArchiveReviewPage(database, username));
            return true;
        }
        finally { Interlocked.Exchange(ref _opening, 0); }
    }
}
