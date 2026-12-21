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
    private bool _isAppeared;
    private bool _isListeningForLock;
    private bool _hasCheckedLockOverlay;
    private int _appearanceVersion;
    private int _languageRefreshVersion;

    protected virtual bool ShowSharedToolbar => true;

    protected LocalizedContentPage()
    {
        RegisterLivePage(this);
        AppLayout.ApplyDirection(this);
        HandlerChanged += HandleHandlerChanged;
    }

    protected override async void OnAppearing()
    {
        _appearanceVersion++;
        DiagnosticLog.Write($"OnAppearing {DiagnosticLog.PageName(this)} " +
            DiagnosticLog.StackState(Navigation));
        base.OnAppearing();
        _isAppeared = true;
        EnsurePageChromeWhenIdle();
        EnsureLockSubscription();
        RefreshLockVisibility("appearing");
        if (await WaitForAppearingNavigationAsync("language refresh"))
            ApplyLanguageAndDirection();
    }

    protected override void OnDisappearing()
    {
        _appearanceVersion++;
        _isAppeared = false;
        DiagnosticLog.Write($"OnDisappearing {DiagnosticLog.PageName(this)} " +
            DiagnosticLog.StackState(Navigation));
        if (_uploadLock != null && _isListeningForLock)
        {
            _uploadLock.Changed -= HandleLockChanged;
            _isListeningForLock = false;
            DiagnosticLog.Write($"UploadLock unsubscribed page={DiagnosticLog.PageName(this)} reason=disappearing");
        }
        base.OnDisappearing();
    }

    protected async Task<bool> WaitForAppearingNavigationAsync(string work = "reload")
    {
        int version = _appearanceVersion;
        if (DiagnosticNavigation.IsNavigating)
        {
            DiagnosticLog.Write($"Deferred {work} page={DiagnosticLog.PageName(this)}");
            await DiagnosticNavigation.RunAfterNavigationAsync(() => Task.CompletedTask);
            DiagnosticLog.Write($"Deferred {work} {(version == _appearanceVersion ? "running" : "skipped")} page={DiagnosticLog.PageName(this)}");
        }
        return version == _appearanceVersion;
    }

    private void EnsurePageChromeWhenIdle()
    {
        if (!DiagnosticNavigation.IsNavigating)
        {
            EnsurePageChrome("immediate chrome");
            return;
        }
        DiagnosticLog.Write($"Deferred chrome page={DiagnosticLog.PageName(this)}");
        FinishDeferredChrome();
    }

    private async void FinishDeferredChrome()
    {
        await DiagnosticNavigation.RunAfterNavigationAsync(() => Task.CompletedTask);
        DiagnosticLog.Write($"Deferred chrome running page={DiagnosticLog.PageName(this)}");
        EnsurePageChrome("deferred render after navigation");
    }

    protected override void OnPropertyChanged(string propertyName)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == ContentProperty.PropertyName && Handler != null && !_isWrappingContent)
            EnsurePageChromeWhenIdle();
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

    private void EnsurePageChrome(string reason)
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
            EnsureLockSubscription();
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
                    RefreshLockVisibility(reason);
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
        EnsurePageChromeWhenIdle();
    }

    private void EnsureLockSubscription()
    {
        if (!_isAppeared || _uploadLock == null || _isListeningForLock) return;
        _uploadLock.Changed += HandleLockChanged;
        _isListeningForLock = true;
        DiagnosticLog.Write($"UploadLock subscribed page={DiagnosticLog.PageName(this)} overlayInstalled={_lockOverlay != null}");
    }

    private void HandleLockChanged(bool locked) => RefreshLockVisibility($"notification locked={locked}");

    private void RefreshLockVisibility(string reason)
    {
        bool? locked = _uploadLock?.IsLocked;
        bool loggedIn = _auth?.IsLoggedIn ?? false;
        if (_lockOverlay == null)
        {
            DiagnosticLog.Write($"UploadLock overlay unavailable page={DiagnosticLog.PageName(this)} reason={reason} locked={locked} loggedIn={loggedIn}");
            return;
        }
        bool wasVisible = _lockOverlay.IsVisible;
        bool visible = locked == true && loggedIn;
        _lockOverlay.IsVisible = visible;
        string checkReason = _hasCheckedLockOverlay ? reason : $"startup check / {reason}";
        _hasCheckedLockOverlay = true;
        DiagnosticLog.Write($"UploadLock overlay page={DiagnosticLog.PageName(this)} reason={checkReason} locked={locked} loggedIn={loggedIn} wasVisible={wasVisible} visible={visible} transition={(wasVisible == visible ? "unchanged" : visible ? "shown" : "hidden")}");
    }

    private void ApplyPageAndToolbarStrings()
    {
        ApplyLocalizedStrings();
        _toolbar?.ApplyLocalizedStrings();
        _lockOverlay?.ApplyLocalizedStrings();
    }

    internal void ApplyLanguageAndDirection()
    {
        if (DiagnosticNavigation.IsNavigating)
        {
            int version = ++_languageRefreshVersion;
            DiagnosticLog.Write($"Deferred render page={DiagnosticLog.PageName(this)}");
            FinishDeferredLanguageRefresh(version);
            return;
        }
        AppLayout.ApplyDirection(this);
        ApplyPageAndToolbarStrings();
    }

    private async void FinishDeferredLanguageRefresh(int version)
    {
        await DiagnosticNavigation.RunAfterNavigationAsync(() => Task.CompletedTask);
        if (version == _languageRefreshVersion)
        {
            DiagnosticLog.Write($"Deferred render running page={DiagnosticLog.PageName(this)}");
            ApplyLanguageAndDirection();
        }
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
