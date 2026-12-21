using Specter.Services;

namespace Specter.Views;

// One full-page blocker used by every LocalizedContentPage while this device is locked.
public sealed class UploadLockOverlay : ContentView
{
    private readonly LocalizedContentPage _page;
    private readonly SyncService _sync;
    private readonly DatabaseService _accounts;
    private readonly UploadLockService _lock;
    private readonly Label _message;
    private readonly Button _download;
    private readonly Button _unlock;
    private bool _busy;

    public UploadLockOverlay(LocalizedContentPage page, SyncService sync,
        DatabaseService accounts, UploadLockService uploadLock)
    {
        _page = page;
        _sync = sync;
        _accounts = accounts;
        _lock = uploadLock;
        BackgroundColor = Color.FromArgb("#111827");
        _message = new Label
        {
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _download = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White
        };
        _unlock = new Button
        {
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White
        };
        _download.Clicked += async (_, _) => await DownloadAsync();
        _unlock.Clicked += async (_, _) => await UnlockAsync();
        Content = new Grid
        {
            Padding = new Thickness(24),
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 18,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    MaximumWidthRequest = 500,
                    Children = { _message, _download, _unlock }
                }
            }
        };
        ApplyLocalizedStrings();
    }

    public void ApplyLocalizedStrings()
    {
        _message.Text = AppStrings.SyncLockedAfterUpload;
        _download.Text = _busy ? AppStrings.SyncDownloading : AppStrings.SyncDownload;
        _unlock.Text = AppStrings.SyncUnlock;
    }

    private async Task DownloadAsync()
    {
        if (_busy) return;
        DiagnosticLog.Write($"UploadLock Download tapped page={DiagnosticLog.PageName(_page)}");
        _busy = true;
        UpdateButtons();
        try
        {
            string password = _accounts.GetDbPassword() ?? "";
            if (string.IsNullOrEmpty(password))
                throw new InvalidOperationException(AppStrings.SyncDatabasePasswordRequired);
            bool downloaded = await SyncFlow.DownloadAsync(_page, _sync, password);
            DiagnosticLog.Write($"UploadLock Download result page={DiagnosticLog.PageName(_page)} success={downloaded} locked={_lock.IsLocked}");
        }
        catch (Exception exception)
        {
            DiagnosticLog.Write($"UploadLock Download exception page={DiagnosticLog.PageName(_page)} type={exception.GetType().FullName} message={exception.Message} HResult=0x{exception.HResult:X8}");
            System.Diagnostics.Debug.WriteLine($"[UploadLock.Download] {exception}");
            await _page.DisplayAlert(AppStrings.Error,
                AppStrings.SyncFailed(exception.Message), AppStrings.Ok);
        }
        finally { _busy = false; UpdateButtons(); }
    }

    private async Task UnlockAsync()
    {
        if (_busy) return;
        DiagnosticLog.Write($"UploadLock Unlock tapped page={DiagnosticLog.PageName(_page)} locked={_lock.IsLocked}");
        _busy = true;
        UpdateButtons();
        try
        {
            bool confirmed = await _page.DisplayAlert(AppStrings.SyncTitle,
                AppStrings.SyncUnlockWarning, AppStrings.SyncUnlock, AppStrings.Cancel);
            DiagnosticLog.Write($"UploadLock confirmation page={DiagnosticLog.PageName(_page)} result={(confirmed ? "Unlock" : "Cancel")}");
            if (confirmed)
            {
                try { _lock.SetLocked(false, "confirmed Unlock"); }
                catch (Exception exception)
                {
                    DiagnosticLog.Write($"UploadLock Unlock delete error page={DiagnosticLog.PageName(_page)} type={exception.GetType().FullName} message={exception.Message} HResult=0x{exception.HResult:X8}");
                    await _page.DisplayAlert(AppStrings.Error,
                        AppStrings.SyncUnlockDeleteFailed(exception.Message), AppStrings.Ok);
                    return;
                }
                DiagnosticLog.Write($"UploadLock Unlock completed page={DiagnosticLog.PageName(_page)} locked={_lock.IsLocked}");
                AppToolbarConfiguration.NotifyReload();
            }
        }
        catch (Exception exception)
        {
            DiagnosticLog.Write($"UploadLock Unlock exception page={DiagnosticLog.PageName(_page)} type={exception.GetType().FullName} message={exception.Message} HResult=0x{exception.HResult:X8}");
            System.Diagnostics.Debug.WriteLine($"[UploadLock.Unlock] {exception}");
            await _page.DisplayAlert(AppStrings.Error,
                AppStrings.SyncFailed(exception.Message), AppStrings.Ok);
        }
        finally { _busy = false; UpdateButtons(); }
    }

    private void UpdateButtons()
    {
        _download.IsEnabled = !_busy;
        _unlock.IsEnabled = !_busy;
        ApplyLocalizedStrings();
    }
}
