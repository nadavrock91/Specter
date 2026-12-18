using System.Diagnostics;
using Specter.Services;

namespace Specter.Views;

public abstract class LocalizedContentPage : ContentPage
{
    private static readonly object LivePagesLock = new();
    private static readonly List<WeakReference<LocalizedContentPage>> LivePages = new();
    private AppToolbar? _toolbar;
    private Grid? _toolbarHost;
    private Grid? _pageHost;
    private UploadLockOverlay? _lockOverlay;
    private UploadLockService? _uploadLock;
    private AuthService? _auth;
    private bool _isWrappingContent;
    private bool _isListeningForLock;

    protected virtual bool ShowSharedToolbar => true;

    protected LocalizedContentPage()
    {
        RegisterLivePage(this);
        AppLayout.ApplyDirection(this);
        HandlerChanged += HandleHandlerChanged;
    }

    protected override void OnAppearing()
    {
        DiagnosticLog.Write($"OnAppearing {DiagnosticLog.PageName(this)} " +
            DiagnosticLog.StackState(Navigation));
        base.OnAppearing();
        EnsurePageChrome();
        if (_uploadLock != null && !_isListeningForLock)
        {
            _uploadLock.Changed += HandleLockChanged;
            _isListeningForLock = true;
        }
        RefreshLockVisibility();
        ApplyLanguageAndDirection();
    }

    protected override void OnDisappearing()
    {
        DiagnosticLog.Write($"OnDisappearing {DiagnosticLog.PageName(this)} " +
            DiagnosticLog.StackState(Navigation));
        if (_uploadLock != null && _isListeningForLock)
        {
            _uploadLock.Changed -= HandleLockChanged;
            _isListeningForLock = false;
        }
        base.OnDisappearing();
    }

    protected override void OnPropertyChanged(string propertyName)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == ContentProperty.PropertyName && Handler != null && !_isWrappingContent)
            EnsurePageChrome();
    }

    protected abstract void ApplyLocalizedStrings();

    protected virtual Task RefreshPrivacyContentAsync() => Task.CompletedTask;

    internal async Task RefreshAfterPrivacyToggleAsync()
    {
        ApplyPageAndToolbarStrings();
        await RefreshPrivacyContentAsync();
    }

    internal virtual async Task RefreshAfterSyncAsync()
    {
        ApplyLanguageAndDirection();
        await RefreshPrivacyContentAsync();
    }

    private void EnsurePageChrome()
    {
        if (_isWrappingContent || Content == null || Content == _pageHost)
            return;
        _isWrappingContent = true;
        try
        {
            View pageContent = Content;
            Content = null;
            if (ShowSharedToolbar)
            {
                var navigation = MauiProgram.AppServices?.GetService(
                    typeof(AppToolbarNavigationService)) as AppToolbarNavigationService;
                if (navigation == null)
                {
                    const string message =
                        "Unable to add the shared app toolbar because AppToolbarNavigationService " +
                        "could not be resolved from the app service provider.";
                    Debug.WriteLine(message);
#if DEBUG
                    throw new InvalidOperationException(message);
#endif
                }
                else
                {
                    var clientDatabase = MauiProgram.AppServices?.GetService(
                        typeof(ClientDatabaseService)) as ClientDatabaseService;
                    var auth = MauiProgram.AppServices?.GetService(typeof(AuthService)) as AuthService;
                    if (clientDatabase == null || auth == null)
                        throw new InvalidOperationException("Unable to add the shared toolbar because its database or authentication service is unavailable.");
                    _toolbar ??= new AppToolbar(this, navigation, clientDatabase, auth);
                    if (_toolbar.Parent is Grid previousToolbarHost)
                        previousToolbarHost.Remove(_toolbar);
                    _toolbarHost = new Grid
                    {
                        RowDefinitions =
                        {
                            new RowDefinition(GridLength.Auto),
                            new RowDefinition(GridLength.Star)
                        }
                    };
                    _toolbarHost.Add(_toolbar, 0, 0);
                    _toolbarHost.Add(pageContent, 0, 1);
                    pageContent = _toolbarHost;
                }
            }

            var services = MauiProgram.AppServices;
            _uploadLock ??= services?.GetService(typeof(UploadLockService)) as UploadLockService;
            _auth ??= services?.GetService(typeof(AuthService)) as AuthService;
            if (_uploadLock != null)
            {
                if (_lockOverlay == null)
                {
                    var sync = services?.GetService(typeof(SyncService)) as SyncService;
                    var accounts = services?.GetService(typeof(DatabaseService)) as DatabaseService;
                    if (sync != null && accounts != null)
                        _lockOverlay = new UploadLockOverlay(this, sync, accounts, _uploadLock)
                        { ZIndex = 1 };
                }
                if (_lockOverlay != null)
                {
                    if (_lockOverlay.Parent is Grid previousPageHost)
                        previousPageHost.Remove(_lockOverlay);
                    _pageHost = new Grid();
                    _pageHost.Add(pageContent);
                    _pageHost.Add(_lockOverlay);
                    Content = _pageHost;
                    RefreshLockVisibility();
                    return;
                }
            }
            Content = pageContent;
        }
        finally
        {
            _isWrappingContent = false;
        }
    }

    private void HandleHandlerChanged(object? sender, EventArgs e)
    {
        EnsurePageChrome();
    }

    private void HandleLockChanged(bool locked) => RefreshLockVisibility();

    private void RefreshLockVisibility()
    {
        if (_lockOverlay != null && _uploadLock != null)
            _lockOverlay.IsVisible = _uploadLock.IsLocked && (_auth?.IsLoggedIn ?? false);
    }

    private void ApplyPageAndToolbarStrings()
    {
        ApplyLocalizedStrings();
        _toolbar?.ApplyLocalizedStrings();
        _lockOverlay?.ApplyLocalizedStrings();
    }

    internal void ApplyLanguageAndDirection()
    {
        AppLayout.ApplyDirection(this);
        ApplyPageAndToolbarStrings();
    }

    internal static void ApplyLanguageAndDirectionToLivePages()
    {
        List<LocalizedContentPage> pages = new();
        lock (LivePagesLock)
        {
            for (int index = LivePages.Count - 1; index >= 0; index--)
            {
                if (LivePages[index].TryGetTarget(out var page))
                    pages.Add(page);
                else
                    LivePages.RemoveAt(index);
            }
        }

        foreach (var page in pages)
            page.ApplyLanguageAndDirection();
    }

    internal static async Task RefreshSetupOnLivePagesAsync()
    {
        List<LocalizedContentPage> pages = new();
        lock (LivePagesLock)
        {
            for (int index = LivePages.Count - 1; index >= 0; index--)
            {
                if (LivePages[index].TryGetTarget(out var page)) pages.Add(page);
                else LivePages.RemoveAt(index);
            }
        }
        foreach (var page in pages.Where(page => page.Handler != null))
            await page.RefreshAfterSyncAsync();
    }

    private static void RegisterLivePage(LocalizedContentPage page)
    {
        lock (LivePagesLock)
        {
            for (int index = LivePages.Count - 1; index >= 0; index--)
            {
                if (!LivePages[index].TryGetTarget(out _))
                    LivePages.RemoveAt(index);
            }

            LivePages.Add(new WeakReference<LocalizedContentPage>(page));
        }
    }
}
