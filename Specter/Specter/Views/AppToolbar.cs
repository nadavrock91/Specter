using Specter.Services;

namespace Specter.Views;

public sealed class AppToolbar : ContentView
{
    private readonly LocalizedContentPage _owner;
    private readonly AppToolbarNavigationService _navigation;
    private readonly ClientDatabaseService _database;
    private readonly AuthService _auth;
    private readonly List<Button> _buttons = new();
    private readonly HorizontalStackLayout _buttonRow;
    private readonly ScrollView _scrollView;
    private bool _isActionRunning;
    private bool _isListeningForConfigurationChanges;
    private int _reloadVersion;

    public AppToolbar(
        LocalizedContentPage owner,
        AppToolbarNavigationService navigation,
        ClientDatabaseService database,
        AuthService auth)
    {
        _owner = owner;
        _navigation = navigation;
        _database = database;
        _auth = auth;
        BackgroundColor = Color.FromArgb("#24243A");
        Padding = new Thickness(6, 4);

        _buttonRow = new HorizontalStackLayout { Spacing = 6 };
        _scrollView = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = _buttonRow
        };
        Content = _scrollView;

        Loaded += (_, _) =>
        {
            StartListening();
            _ = ReloadButtonsAsync();
            AppLayout.ScrollToFlowStart(_scrollView, _buttonRow);
        };
        Unloaded += (_, _) => StopListening();
        _ = ReloadButtonsAsync();
    }

    public void ApplyLocalizedStrings() => _ = ReloadButtonsAsync();

    private void StartListening()
    {
        if (_isListeningForConfigurationChanges) return;
        AppToolbarConfiguration.Changed += HandleConfigurationChanged;
        _isListeningForConfigurationChanges = true;
    }

    private void StopListening()
    {
        if (!_isListeningForConfigurationChanges) return;
        AppToolbarConfiguration.Changed -= HandleConfigurationChanged;
        _isListeningForConfigurationChanges = false;
    }

    private void HandleConfigurationChanged() =>
        MainThread.BeginInvokeOnMainThread(() => _ = ReloadButtonsAsync());

    private async Task ReloadButtonsAsync()
    {
        int version = ++_reloadVersion;
        try
        {
            var items = await AppToolbarConfiguration.GetItemsAsync(
                _database, _auth.CurrentUsername);
            if (version == _reloadVersion) BuildButtons(items);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[AppToolbar.Reload] {exception}");
        }
    }

    private void BuildButtons(IReadOnlyList<AppToolbarItem> items)
    {
        _buttonRow.Children.Clear();
        _buttons.Clear();

        AddDestinationButton(AppStrings.HomeTitle, AppToolbarDestination.Home);
        foreach (var item in items.Where(item => item.IsVisible))
        {
            if (item.Destination == AppToolbarDestination.Privacy)
            {
                var privacyButton = CreateButton(
                    AppStrings.PrivacyMode
                        ? AppStrings.ToolbarPrivacyOn
                        : AppStrings.ToolbarPrivacyOff);
                privacyButton.Clicked += async (_, _) => await RunActionAsync(
                    () => _navigation.TogglePrivacyAsync(_owner));
                _buttonRow.Children.Add(privacyButton);
                continue;
            }

            if (item.Destination == AppToolbarDestination.QuickCall)
            {
                var quickCallButton = CreateButton(AppStrings.QuickCallAction);
                quickCallButton.Clicked += async (_, _) => await RunActionAsync(
                    _navigation.LogQuickCallAsync);
                _buttonRow.Children.Add(quickCallButton);
                continue;
            }

            if (item.Destination is AppToolbarDestination.Upload or AppToolbarDestination.Download)
            {
                var syncButton = CreateButton(AppStrings.ToolbarDestination(item.Code));
                syncButton.Clicked += async (_, _) => await RunSyncActionAsync(syncButton,
                    item.Destination);
                _buttonRow.Children.Add(syncButton);
                continue;
            }

            AddDestinationButton(
                AppStrings.ToolbarDestination(item.Code),
                item.Destination);
        }

        SetButtonsEnabled(!_isActionRunning);
        AppLayout.ScrollToFlowStart(_scrollView, _buttonRow);
    }

    private void AddDestinationButton(string text, AppToolbarDestination destination)
    {
        var button = CreateButton(text);
        button.Clicked += async (_, _) => await NavigateAsync(destination);
        _buttonRow.Children.Add(button);
    }

    private async Task NavigateAsync(AppToolbarDestination destination) =>
        await RunActionAsync(() => _navigation.NavigateAsync(_owner, destination));

    private async Task RunSyncActionAsync(Button button, AppToolbarDestination destination)
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        SetButtonsEnabled(false);
        button.Text = destination == AppToolbarDestination.Upload
            ? AppStrings.SyncUploading : AppStrings.SyncDownloading;
        try
        {
            if (destination == AppToolbarDestination.Upload)
                await _navigation.UploadAsync(_owner);
            else
                await _navigation.DownloadAsync(_owner);
        }
        finally
        {
            _isActionRunning = false;
            await ReloadButtonsAsync();
        }
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        if (_isActionRunning) return;

        _isActionRunning = true;
        SetButtonsEnabled(false);
        try
        {
            await action();
        }
        finally
        {
            _isActionRunning = false;
            await ReloadButtonsAsync();
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        foreach (var button in _buttons)
            button.IsEnabled = enabled;
    }

    private Button CreateButton(string text)
    {
        var button = new Button
        {
            Text = text,
            FontSize = 11,
            HeightRequest = 34,
            Padding = new Thickness(10, 0),
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 6
        };
        _buttons.Add(button);
        return button;
    }
}
