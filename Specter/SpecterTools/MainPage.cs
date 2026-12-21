using Specter.Services;

namespace SpecterTools;

public sealed class MainPage : ContentPage
{
    private const string RememberPreferenceKey = "specter_tools_remember";
    private readonly SharedDataLocationService _locations;
    private readonly ISharedLanguageStore _languageStore;
    private readonly AuthService _auth;
    private readonly ClientDatabaseService _clients;
    private readonly PointsService _points;
    private readonly UploadLockService _uploadLock;
    private Label? _pointsLabel;
    private Label? _callsLabel;
    private Button? _quickCallButton;
    private Label? _loginStatusLabel;
    private Label? _lockStatusLabel;
    private FileSystemWatcher? _languageWatcher;
    private bool _busy;
    private bool _restoreAttempted;

    public MainPage(
        SharedDataLocationService locations,
        ISharedLanguageStore languageStore,
        AuthService auth,
        ClientDatabaseService clients,
        PointsService points,
        UploadLockService uploadLock)
    {
        _locations = locations;
        _languageStore = languageStore;
        _auth = auth;
        _clients = clients;
        _points = points;
        _uploadLock = uploadLock;
        _uploadLock.Changed += locked => UpdateLockState($"notification locked={locked}");
        LoginControlStyles.ApplyTo(Resources);
        BackgroundColor = Color.FromArgb("#111827");
        AppStrings.LanguageChanged += Rebuild;
        Rebuild();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_locations.IsResolved && !_auth.IsLoggedIn && !_restoreAttempted)
        {
            _restoreAttempted = true;
            try
            {
                if (Preferences.Get(RememberPreferenceKey, false) &&
                    await _auth.TryRestoreSessionAsync())
                    Rebuild();
            }
            catch (DatabaseAccessException exception)
            {
                Rebuild();
                if (_loginStatusLabel != null)
                    _loginStatusLabel.Text = AppStrings.DatabaseError(exception.Message);
            }
            catch (Exception exception)
            {
                Rebuild();
                if (_loginStatusLabel != null)
                    _loginStatusLabel.Text = AppStrings.ToolsError(exception.Message);
            }
        }
        await RefreshFromExternalAsync();
    }

    public async Task RefreshFromExternalAsync()
    {
        if (!_auth.IsLoggedIn || !_locations.IsResolved || _busy)
            return;
        try
        {
            AppLanguage? sharedLanguage = _languageStore.Read();
            if (sharedLanguage != null && sharedLanguage != AppStrings.Language)
            {
                AppStrings.Initialize();
                Rebuild();
            }
            await RefreshTotalsAsync();
            UpdateLockState("external refresh");
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[SpecterTools.Refresh] {exception}");
        }
    }

    public void Reload()
    {
        StartLanguageWatcher();
        _uploadLock.StartWatching();
        Rebuild();
    }

    private void Rebuild()
    {
        AppLayout.ApplyDirection(this);
        Title = AppStrings.ToolsTitle;
        Content = !_locations.IsResolved
            ? BuildLocationPanel()
            : _auth.IsLoggedIn
                ? BuildPointsPanel()
                : BuildLoginPanel();
        UpdateLockState("page rebuild/startup check");
    }

    private View BuildLocationPanel()
    {
        var message = new Label { Text = AppStrings.ToolsDataLocationRequired, TextColor = Colors.White };
        var choose = Button(AppStrings.ToolsBrowse);
        choose.Clicked += async (_, _) =>
        {
            if (!await _locations.PickAsync())
            {
                message.Text = AppStrings.ToolsLocationMissingDatabases;
                return;
            }
            AppStrings.ConfigureLanguageStore(_languageStore);
            AppStrings.Initialize();
            _restoreAttempted = false;
            Reload();
        };
        return Panel(
            Heading(AppStrings.ToolsDataLocationHeading),
            message,
            choose);
    }

    private View BuildLoginPanel()
    {
        var username = new Entry { Placeholder = AppStrings.ToolsUsername };
        var password = new Entry
        {
            Placeholder = AppStrings.ToolsPassword,
            IsPassword = true
        };
        var remember = new CheckBox { IsChecked = Preferences.Get(RememberPreferenceKey, false) };
        var status = new Label { TextColor = Color.FromArgb("#FCA5A5") };
        _lockStatusLabel = new Label { TextColor = Color.FromArgb("#FCD34D") };
        _loginStatusLabel = status;
        var login = Button(AppStrings.ToolsLogin);
        login.Clicked += async (_, _) =>
        {
            if (_busy) return;
            if (!_locations.HasRequiredDatabases)
            {
                status.Text = AppStrings.ToolsLocationMissingDatabases;
                return;
            }
            _busy = true;
            login.IsEnabled = false;
            try
            {
                bool success = await _auth.LoginAsync(username.Text ?? "", password.Text ?? "");
                if (!success)
                {
                    status.Text = AppStrings.ToolsLoginFailed;
                    return;
                }
                Preferences.Set(RememberPreferenceKey, remember.IsChecked);
                if (!remember.IsChecked)
                {
                    SecureStorage.Remove(AuthService.SessionUserKey);
                    SecureStorage.Remove(AuthService.SessionPasswordKey);
                }
                Rebuild();
                await RefreshTotalsAsync();
            }
            catch (DatabaseAccessException exception)
            {
                status.Text = AppStrings.DatabaseError(exception.Message);
            }
            catch (Exception exception)
            {
                status.Text = AppStrings.ToolsError(exception.Message);
            }
            finally
            {
                _busy = false;
                login.IsEnabled = true;
            }
        };
        var reset = Button(AppStrings.ToolsResetLocation);
        reset.Clicked += async (_, _) => await ResetLocationAsync();
        return Panel(
            Heading(AppStrings.ToolsTitle),
            username,
            password,
            new HorizontalStackLayout
            {
                Spacing = 6,
                Children = { remember, new Label { Text = AppStrings.ToolsRememberMe, TextColor = Colors.White, VerticalTextAlignment = TextAlignment.Center } }
            },
            login,
            reset,
            _lockStatusLabel,
            status);
    }

    private View BuildPointsPanel()
    {
        _pointsLabel = new Label
        {
            FontSize = 30,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#FCD34D"),
            HorizontalTextAlignment = TextAlignment.Center
        };
        _callsLabel = new Label
        {
            FontSize = 17,
            TextColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _quickCallButton = Button(AppStrings.ToolsQuickCall);
        _quickCallButton.FontSize = 22;
        _quickCallButton.HeightRequest = 72;
        _quickCallButton.BackgroundColor = Color.FromArgb("#15803D");
        _quickCallButton.Clicked += async (_, _) => await LogCallAsync();
        _lockStatusLabel = new Label
        {
            TextColor = Color.FromArgb("#FCD34D"),
            HorizontalTextAlignment = TextAlignment.Center
        };
        var logout = Button(AppStrings.ToolsLogout);
        logout.Clicked += async (_, _) =>
        {
            await _auth.Logout();
            Preferences.Set(RememberPreferenceKey, false);
            _restoreAttempted = true;
            Rebuild();
        };
        var reset = Button(AppStrings.ToolsResetLocation);
        reset.Clicked += async (_, _) => await ResetLocationAsync();
        _ = RefreshTotalsAsync();
        return Panel(
            Heading(AppStrings.ToolsTitle),
            _pointsLabel,
            _callsLabel,
            _quickCallButton,
            _lockStatusLabel,
            logout,
            reset);
    }

    private async Task LogCallAsync()
    {
        if (_busy || _quickCallButton == null || _uploadLock.IsLocked) return;
        _busy = true;
        _quickCallButton.IsEnabled = false;
        try
        {
            await _points.RecordActionAsync(
                _clients,
                _auth.CurrentUsername,
                PointActionCodes.CallAttempt);
            await RefreshTotalsAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlert(AppStrings.ToolsTitle, AppStrings.ToolsError(exception.Message), AppStrings.Ok);
        }
        finally
        {
            _busy = false;
            _quickCallButton.IsEnabled = !_uploadLock.IsLocked;
        }
    }

    private async Task RefreshTotalsAsync()
    {
        if (_pointsLabel == null || _callsLabel == null || !_auth.IsLoggedIn)
            return;
        var dashboard = await _points.GetDashboardAsync(_clients, _auth.CurrentUsername);
        int calls = await _points.GetTodayActionCountAsync(
            _clients,
            _auth.CurrentUsername,
            PointActionCodes.CallAttempt);
        _pointsLabel.Text = AppStrings.ToolsTodayPoints(dashboard.Today);
        _callsLabel.Text = AppStrings.ToolsTodayCalls(calls);
    }

    private async Task ResetLocationAsync()
    {
        if (_auth.IsLoggedIn)
            await _auth.Logout();
        _locations.Reset();
        _uploadLock.StopWatching();
        _languageWatcher?.Dispose();
        _languageWatcher = null;
        Preferences.Set(RememberPreferenceKey, false);
        _restoreAttempted = false;
        Rebuild();
    }

    private void StartLanguageWatcher()
    {
        _languageWatcher?.Dispose();
        _languageWatcher = null;
        if (!_locations.IsResolved)
            return;

        _languageWatcher = new FileSystemWatcher(
            _locations.DataDirectory,
            "specter_language.txt")
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
            EnableRaisingEvents = true
        };
        _languageWatcher.Changed += HandleLanguageFileChanged;
        _languageWatcher.Created += HandleLanguageFileChanged;
        _languageWatcher.Renamed += HandleLanguageFileChanged;
    }

    private void HandleLanguageFileChanged(object sender, FileSystemEventArgs args)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                AppStrings.Initialize();
                Rebuild();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine($"[SpecterTools.Language] {exception}");
            }
        });
    }

    private void UpdateLockState(string reason)
    {
        bool locked = _uploadLock.IsLocked;
        DiagnosticLog.Write($"UploadLock SpecterTools view reason={reason} locked={locked} lockStatusPresent={_lockStatusLabel != null} quickCallPresent={_quickCallButton != null}");
        if (_lockStatusLabel != null)
        {
            _lockStatusLabel.Text = locked ? AppStrings.ToolsLockedAfterUpload : "";
            _lockStatusLabel.IsVisible = locked;
        }
        if (_quickCallButton != null)
            _quickCallButton.IsEnabled = !locked && !_busy;
    }

    private static VerticalStackLayout Panel(params View[] children)
    {
        var panel = new VerticalStackLayout
        {
            Padding = new Thickness(18, 24),
            Spacing = 14
        };
        foreach (View child in children)
            panel.Children.Add(child);
        return panel;
    }

    private static Label Heading(string text) => new()
    {
        Text = text,
        FontSize = 24,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White,
        HorizontalTextAlignment = TextAlignment.Center
    };

    private static Button Button(string text) => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb("#2563EB"),
        TextColor = Colors.White,
        CornerRadius = 8
    };
}
