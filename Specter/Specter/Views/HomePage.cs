using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class HomePage : LocalizedContentPage
{
    private readonly AuthService _authService;
    private readonly BackupService _backup;
    private readonly ClientDatabaseService _clientDb;
    private readonly PointsService _points;
    private readonly StylePresetService _stylePresets;
    private readonly AppToolbarNavigationService _navigation;
    private readonly VerticalStackLayout _homeButtons;
    private readonly VerticalStackLayout _quickAccessSection;
    private readonly HomeQuickAccessService _quickAccess;
    private readonly VerticalStackLayout _mustCallPanel;
    private readonly VerticalStackLayout _focusPanel = new() { Spacing = 6 };
    private List<SalesGameFocus> _focusItems = [];
    private readonly Button _mustCallHeading;
    private readonly VerticalStackLayout _mustCallList;
    private readonly Button _openMustCallButton;
    private List<Client> _mustCallClients = new();
    private bool _mustCallExpanded;
    private string MustCallExpandedPreferenceKey =>
        $"home_must_call_expanded_{_authService.CurrentUsername ?? ""}";
    private bool _isListeningForDestinations;
    private bool _isHomeActionRunning;
    private int _homeButtonsReloadVersion;
    private readonly Label _welcomeLabel;
    private readonly Label _todayPointsLabel;
    private readonly Label _yesterdayPointsLabel;
    private readonly Label _monthAverageLabel;
    private readonly PointsChart _pointsChart;
    private readonly Button _quickCallButton;
    private readonly Button _openPointsButton;
    private readonly Label[] _compactLeadCounts = new Label[5];
    private readonly Label[] _compactLeadCaptions = new Label[5];
    private static readonly LeadAgingBucket[] AgingBuckets =
    [
        LeadAgingBucket.Today,
        LeadAgingBucket.OneDay,
        LeadAgingBucket.TwoToThreeDays,
        LeadAgingBucket.FourToSixDays,
        LeadAgingBucket.SevenOrMoreDays
    ];
    private readonly Label _queueHeading;
    private readonly VerticalStackLayout _queueList;
    private readonly Button _openQueueButton;
    private readonly Button _reviewAutoArchiveButton;
    private int _autoArchiveDueCount;
    private bool _isOpeningAutoArchiveReview;
    private List<Client> _dueClients = new();
    private bool _isQueueActionRunning;
    private bool _isOpeningQueue;
    private bool _isPointsActionRunning;
    private bool _isListeningForPoints;
    private PointsDashboard? _pointsDashboard;

    public HomePage(
        AuthService authService,
        BackupService backup,
        ClientDatabaseService clientDb,
        StylePresetService stylePresets,
        PointsService points, AppToolbarNavigationService navigation)
    {
        _authService = authService;
        _backup = backup;
        _clientDb = clientDb;
        _stylePresets = stylePresets;
        _points = points;
        _navigation = navigation;
        _homeButtons = new VerticalStackLayout { Spacing = 0 };
        _quickAccessSection = new VerticalStackLayout { Spacing = 2, IsVisible = false };
        _quickAccess = new HomeQuickAccessService(_clientDb);
        _mustCallHeading = new Button
        {
            BackgroundColor = Colors.Transparent, TextColor = Colors.White,
            FontSize = 13, FontAttributes = FontAttributes.Bold,
            Padding = new Thickness(0), HeightRequest = 34,
            MinimumHeightRequest = 0, MinimumWidthRequest = 0,
            HorizontalOptions = LayoutOptions.Fill
        };
        _mustCallHeading.Clicked += (_, _) =>
        {
            _mustCallExpanded = !_mustCallExpanded;
            Preferences.Set(MustCallExpandedPreferenceKey, _mustCallExpanded);
            RenderMustCallPanel();
        };
        _mustCallList = new VerticalStackLayout { Spacing = 4, IsVisible = false };
        _openMustCallButton = new Button
        {
            BackgroundColor = Colors.Transparent, TextColor = Color.FromArgb("#90CAF9"),
            FontSize = 11, FontAttributes = FontAttributes.Bold,
            Padding = new Thickness(4, 0), HeightRequest = 32,
            MinimumHeightRequest = 0, MinimumWidthRequest = 0,
            HorizontalOptions = LayoutOptions.End
        };
        SemanticProperties.SetDescription(_openMustCallButton, AppStrings.OpenMustCall);
        _openMustCallButton.Clicked += async (_, _) => await _navigation.NavigateAsync(
            this, AppToolbarDestination.MustCall);
        var mustCallHeader = new Grid { ColumnSpacing = 4,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            } };
        mustCallHeader.Add(_mustCallHeading, 0, 0);
        mustCallHeader.Add(_openMustCallButton, 1, 0);
        _mustCallPanel = new VerticalStackLayout { Spacing = 4, IsVisible = false,
            Children = { mustCallHeader, _mustCallList } };

        _todayPointsLabel = new Label
        {
            FontSize = 34,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#FFD54F"),
            HorizontalTextAlignment = TextAlignment.Center
        };
        _yesterdayPointsLabel = new Label
        {
            FontSize = 15,
            TextColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _monthAverageLabel = new Label
        {
            FontSize = 15,
            TextColor = Color.FromArgb("#90CAF9"),
            HorizontalTextAlignment = TextAlignment.Center
        };
        _pointsChart = new PointsChart(150);
        _quickCallButton = new Button
        {
            BackgroundColor = Color.FromArgb("#2E7D32"),
            TextColor = Colors.White,
            CornerRadius = 8
        };
        _quickCallButton.Clicked += async (_, _) => await LogQuickCallAsync();
        _openPointsButton = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8
        };
        _openPointsButton.Clicked += async (_, _) => await DiagnosticNavigation.PushAsync(Navigation,
            new PointsPage(_clientDb, _points, _authService.CurrentUsername ?? ""));

        _queueHeading = new Label
        {
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };
        _queueList = new VerticalStackLayout { Spacing = 8 };
        _openQueueButton = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 6,
            HeightRequest = 36,
            HorizontalOptions = LayoutOptions.Start
        };
        _openQueueButton.Clicked += async (_, _) => await OpenQueueAsync();
        _reviewAutoArchiveButton = new Button
        {
            BackgroundColor = Color.FromArgb("#6D4C41"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 44
        };
        _reviewAutoArchiveButton.Clicked += async (_, _) => await OpenAutoArchiveReviewAsync();

        _welcomeLabel = new Label
        {
            FontSize = 28,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var compactAgingRow = new Grid { ColumnSpacing = 4 };
        string[] bucketColors = ["#4CAF50", "#FFD54F", "#FF7043", "#EF5350", "#9E9E9E"];
        for (int index = 0; index < AgingBuckets.Length; index++)
        {
            compactAgingRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var count = AppLayout.KeepLeftToRight(new Label
            {
                Text = "0",
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(bucketColors[index]),
                HorizontalTextAlignment = TextAlignment.Center
            });
            var caption = new Label
            {
                FontSize = 11,
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center
            };
            _compactLeadCounts[index] = count;
            _compactLeadCaptions[index] = caption;
            var tile = new Frame
            {
                BackgroundColor = Color.FromArgb("#303047"),
                BorderColor = Color.FromArgb(bucketColors[index]),
                CornerRadius = 6,
                Padding = new Thickness(2, 4),
                HasShadow = false,
                Content = new VerticalStackLayout { Spacing = 0, Children = { count, caption } }
            };
            LeadAgingBucket bucket = AgingBuckets[index];
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await DiagnosticNavigation.PushAsync(Navigation,
                new ClientsPage(_authService, _clientDb, bucket));
            tile.GestureRecognizers.Add(tap);
            compactAgingRow.Add(tile, index, 0);
        }

        var queueSection = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                _queueHeading,
                _queueList,
                _openQueueButton
            }
        };

        var pointsSection = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 10,
            Padding = new Thickness(14),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    _todayPointsLabel,
                    new HorizontalStackLayout
                    {
                        Spacing = 20,
                        HorizontalOptions = LayoutOptions.Center,
                        Children = { _yesterdayPointsLabel, _monthAverageLabel }
                    },
                    compactAgingRow,
                    _pointsChart,
                    new HorizontalStackLayout
                    {
                        Spacing = 10,
                        HorizontalOptions = LayoutOptions.Center,
                        Children = { _quickCallButton, _openPointsButton }
                    }
                }
            }
        };

        var buttonSections = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { _quickAccessSection, _homeButtons }
        };

        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(30, 0, 30, 30),
                Spacing = 20,
                VerticalOptions = LayoutOptions.Start,
                Children =
                {
                    _mustCallPanel,
                    _focusPanel,
                    pointsSection,
                    _welcomeLabel,
                    _reviewAutoArchiveButton,
                    queueSection,
                    buttonSections
                }
            }
        };

        ApplyLocalizedStrings();
    }

    private async Task ReloadHomeButtonsAsync()
    {
        int version = ++_homeButtonsReloadVersion;
        var items = await AppToolbarConfiguration.GetItemsAsync(
            _clientDb, _authService.CurrentUsername ?? "");
        var pinned = await _quickAccess.GetPinnedAsync(_authService.CurrentUsername ?? "");
        if (version != _homeButtonsReloadVersion) return;
        var visible = items.Where(item => item.IsVisibleOnHome).ToList();
        _quickAccessSection.Children.Clear();
        var favorites = AppToolbarConfiguration.OrderHomeItems(
            visible.Where(item => pinned.Contains(item.Code)), HomeSortModes.Az);
        _quickAccessSection.IsVisible = favorites.Count > 0;
        if (favorites.Count > 0)
        {
            _quickAccessSection.Children.Add(new Label { Text = AppStrings.QuickAccessTitle,
                TextColor = Color.FromArgb("#90CAF9"), FontSize = 18,
                FontAttributes = FontAttributes.Bold });
            foreach (var item in favorites)
                _quickAccessSection.Children.Add(CreateHomeButton(item, true));
        }
        _homeButtons.Children.Clear();
        string sortMode = AppToolbarConfiguration.HomeSortMode(items);
        string? previousRange = null;
        foreach (var item in AppToolbarConfiguration.OrderHomeItems(visible, sortMode))
        {
            if (sortMode != HomeSortModes.Manual)
            {
                string range = AppToolbarConfiguration.HomeRangeFor(AppStrings.HomeDestination(item.Code));
                if (range != previousRange)
                {
                    _homeButtons.Children.Add(new Label { Text = range,
                        TextColor = Color.FromArgb("#90CAF9"), FontSize = 13,
                        FontAttributes = FontAttributes.Bold,
                        Margin = new Thickness(2,
                            previousRange == null && favorites.Count > 0 ? 0 : 8, 0, 2) });
                    previousRange = range;
                }
            }
            _homeButtons.Children.Add(CreateHomeButton(item, pinned.Contains(item.Code)));
        }
    }

    private View CreateHomeButton(AppToolbarItem item, bool pinned)
    {
        var definition = AppToolbarConfiguration.Definition(item.Code);
        var button = new Button
        {
            Text = AppStrings.HomeDestination(item.Code), TextColor = Colors.White,
            CornerRadius = 8, HeightRequest = definition.HomeHeight,
            FontAttributes = definition.HomeBold ? FontAttributes.Bold : FontAttributes.None,
            Padding = AppLayout.IsRightToLeft ? new Thickness(38, 0, 10, 0)
                : new Thickness(10, 0, 38, 0)
        };
        if (!string.IsNullOrEmpty(definition.HomeColor))
            button.BackgroundColor = Color.FromArgb(definition.HomeColor);
        button.Clicked += async (_, _) =>
        {
            if (_isHomeActionRunning) return;
            _isHomeActionRunning = true;
            button.IsEnabled = false;
            try { await _navigation.ExecuteAsync(this, definition); }
            finally { button.IsEnabled = true; _isHomeActionRunning = false; }
        };
        var menu = new Button { Text = AppStrings.HomeQuickAccessMenu,
            WidthRequest = 32, HeightRequest = 32, MinimumWidthRequest = 0,
            FontSize = 18, Padding = new Thickness(0), CornerRadius = 16,
            BackgroundColor = Color.FromArgb("#2A2A3E"), TextColor = Colors.White,
            HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(5, 0) };
        SemanticProperties.SetDescription(menu, pinned
            ? AppStrings.UnpinFromQuickAccess : AppStrings.PinToQuickAccess);
        menu.Clicked += async (_, _) =>
        {
            string option = pinned ? AppStrings.UnpinFromQuickAccess : AppStrings.PinToQuickAccess;
            string? selected = await DisplayActionSheet(AppStrings.HomeDestination(item.Code),
                AppStrings.Cancel, null, option);
            if (selected != option) return;
            try
            {
                await _quickAccess.SetPinnedAsync(_authService.CurrentUsername ?? "", item.Code, !pinned);
            }
            catch (Exception exception)
            {
                await DisplayAlert(AppStrings.Error, exception.Message, AppStrings.Ok);
            }
        };
        var wrapper = new Grid { Margin = new Thickness(0, definition.HomeTopMargin,
            0, definition.HomeBottomMargin) };
        wrapper.Children.Add(button);
        wrapper.Children.Add(menu);
        return wrapper;
    }

    private void OnDestinationConfigurationChanged() =>
        MainThread.BeginInvokeOnMainThread(() => _ = ReloadHomeButtonsAsync());

    private async Task RefreshHomeDataAsync()
    {
        var username = _authService.CurrentUsername ?? "";
        var clients = await _clientDb.GetActiveClientsAsync(username);
        _mustCallClients = await _clientDb.GetMustCallClientsAsync(username);
        _focusItems = await new SalesGameService(_clientDb, username).GetFocusAsync();
        RenderFocusPanel();
        RenderMustCallPanel();
        _dueClients = await _clientDb.GetDueClientsAsync(username);
        _autoArchiveDueCount = (await _clientDb.GetAutoArchiveDueLeadsAsync(username)).Count;
        UpdateAutoArchiveReviewButton();
        var counts = Enum.GetValues<LeadAgingBucket>()
            .ToDictionary(bucket => bucket, _ => 0);
        foreach (var c in clients)
            counts[ClientDatabaseService.GetLeadAging(c).Bucket]++;
        for (int index = 0; index < AgingBuckets.Length; index++)
            _compactLeadCounts[index].Text = counts[AgingBuckets[index]].ToString();
        RenderTodayQueue();
        await RefreshPointsAsync();
    }

    private async Task RefreshPointsAsync()
    {
        _pointsDashboard = await _points.GetDashboardAsync(
            _clientDb,
            _authService.CurrentUsername ?? "");
        RenderPoints();
    }

    private void RenderPoints()
    {
        int today = _pointsDashboard?.Today ?? 0;
        int yesterday = _pointsDashboard?.Yesterday ?? 0;
        double average = _pointsDashboard?.CurrentMonthAverage ?? 0;
        _todayPointsLabel.Text = AppStrings.TodaysPoints(today);
        _yesterdayPointsLabel.Text = AppStrings.YesterdaysPoints(yesterday);
        _monthAverageLabel.Text = AppStrings.MonthPointsAverage(average);
        _quickCallButton.Text = AppStrings.QuickCallAction;
        _openPointsButton.Text = AppStrings.OpenPoints;
        _pointsChart.SetData(
            _pointsDashboard?.LastThirtyDays ?? [],
            monthly: false,
            DateTime.Today);
    }

    private async Task LogQuickCallAsync()
    {
        if (_isPointsActionRunning) return;
        _isPointsActionRunning = true;
        _quickCallButton.IsEnabled = false;
        try
        {
            await _points.RecordActionAsync(
                _clientDb,
                _authService.CurrentUsername ?? "",
                PointActionCodes.CallAttempt);
            await RefreshPointsAsync();
        }
        finally
        {
            _quickCallButton.IsEnabled = true;
            _isPointsActionRunning = false;
        }
    }

    private void RenderTodayQueue()
    {
        _queueList.Children.Clear();
        if (_dueClients.Count == 0)
        {
            _queueHeading.IsVisible = false;
            _openQueueButton.IsVisible = false;
            _queueList.Children.Add(new Label
            {
                Text = AppStrings.NothingDueToday,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        _queueHeading.IsVisible = true;
        _queueHeading.Text = AppStrings.TodaysQueueCount(_dueClients.Count);
        _openQueueButton.IsVisible = true;
        _openQueueButton.Text = AppStrings.OpenQueue(_dueClients.Count);
        foreach (var client in _dueClients.Take(3))
        {
            _queueList.Children.Add(new TodayQueueRow(
                client,
                () => RunQueueActionAsync(async () =>
                {
                    await _clientDb.LogCallAttemptAsync(client.Id, client.Username);
                    return true;
                }),
                () => RunQueueActionAsync(
                    () => PostponeFlow.RunAsync(this, _clientDb, client)),
                () => RunQueueActionAsync(
                    () => ArchiveFlow.RunAsync(this, _clientDb, client)),
                RefreshHomeDataAsync));
        }
    }

    private void RenderMustCallPanel()
    {
        var today = DateTime.Today;
        var due = _mustCallClients.Where(c => c.ScheduledDate?.Date <= today).ToList();
        int overdue = due.Count(c => c.ScheduledDate?.Date < today);
        _mustCallPanel.IsVisible = due.Count > 0;
        _mustCallHeading.Text = (_mustCallExpanded
            ? AppStrings.MustCallCollapseArrow : AppStrings.MustCallExpandArrow) + " " +
            AppStrings.MustCallHomeSummary(due.Count, overdue, due.Count - overdue);
        _mustCallList.IsVisible = _mustCallExpanded && due.Count > 0;
        _openMustCallButton.Text = AppStrings.OpenMustCallShort;
        SemanticProperties.SetDescription(_openMustCallButton, AppStrings.OpenMustCall);
        _mustCallList.Children.Clear();
        if (!_mustCallExpanded) return;
        foreach (var client in due)
        {
            var log = new Button { Text = AppStrings.LogCall };
            log.Clicked += async (_, _) =>
            {
                await _clientDb.LogCallAttemptAsync(client.Id, client.Username);
                await RefreshHomeDataAsync();
            };
            var postpone = new Button { Text = AppStrings.Postpone };
            postpone.Clicked += async (_, _) =>
            {
                if (await PostponeFlow.RunAsync(this, _clientDb, client)) await RefreshHomeDataAsync();
            };
            var archive = new Button { Text = AppStrings.Archive };
            archive.Clicked += async (_, _) =>
            {
                if (await ArchiveFlow.RunAsync(this, _clientDb, client)) await RefreshHomeDataAsync();
            };
            _mustCallList.Children.Add(new LeadBoardCard(client, [log, postpone, archive],
                RefreshHomeDataAsync, compact: true));
        }
    }

    private void RenderFocusPanel()
    {
        _focusPanel.Children.Clear();
        _focusPanel.IsVisible = _focusItems.Count > 0;
        if (_focusItems.Count == 0) return;
        _focusPanel.Children.Add(new Label { Text = AppStrings.SalesGameFocusHeading,
            FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        foreach (var item in _focusItems)
        {
            _focusPanel.Children.Add(new Label { Text = item.Title + " · " + item.Reason,
                TextColor = Colors.White, LineBreakMode = LineBreakMode.WordWrap });
            var dismiss = new Button { Text = AppStrings.SalesGameDismiss,
                HorizontalOptions = LayoutOptions.Start };
            dismiss.Clicked += async (_, _) =>
            {
                await new SalesGameService(_clientDb, _authService.CurrentUsername ?? "")
                    .DismissFocusAsync(item.Id);
                await RefreshHomeDataAsync();
            };
            _focusPanel.Children.Add(dismiss);
        }
    }

    private async Task OpenQueueAsync()
    {
        if (_isOpeningQueue) return;
        _isOpeningQueue = true;
        _openQueueButton.IsEnabled = false;
        try
        {
            await DiagnosticNavigation.PushAsync(Navigation, new TodayQueuePage(
                _clientDb, _authService.CurrentUsername ?? ""));
        }
        finally
        {
            _openQueueButton.IsEnabled = true;
            _isOpeningQueue = false;
        }
    }

    private async Task OpenAutoArchiveReviewAsync()
    {
        if (_isOpeningAutoArchiveReview) return;
        _isOpeningAutoArchiveReview = true;
        _reviewAutoArchiveButton.IsEnabled = false;
        try
        {
            await AutoArchiveReviewFlow.TryOpenAsync(this, _clientDb,
                _authService.CurrentUsername ?? "", manual: true);
        }
        finally
        {
            _reviewAutoArchiveButton.IsEnabled = true;
            _isOpeningAutoArchiveReview = false;
        }
    }

    private void UpdateAutoArchiveReviewButton()
    {
        _reviewAutoArchiveButton.IsVisible = _autoArchiveDueCount > 0;
        _reviewAutoArchiveButton.Text = AppStrings.ReviewAutoArchiveCount(_autoArchiveDueCount);
    }

    private async Task RunQueueActionAsync(Func<Task<bool>> action)
    {
        if (_isQueueActionRunning) return;
        _isQueueActionRunning = true;
        try
        {
            if (await action())
                await RefreshHomeDataAsync();
        }
        finally
        {
            _isQueueActionRunning = false;
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.HomeTitle;
        _welcomeLabel.Text = AppStrings.Welcome(_authService.CurrentUsername ?? "");
        _ = ReloadHomeButtonsAsync();
        UpdateAutoArchiveReviewButton();
        for (int index = 0; index < AgingBuckets.Length; index++)
            _compactLeadCaptions[index].Text = AppStrings.LeadAgingBucketTitle(AgingBuckets[index]);
        RenderPoints();
        RenderTodayQueue();
        RenderMustCallPanel();
        RenderFocusPanel();
    }

    protected override async Task RefreshPrivacyContentAsync()
    {
        RenderTodayQueue();
        RenderMustCallPanel();
        await ReloadHomeButtonsAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await RefreshHomeDataAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        if (!_isListeningForDestinations)
        {
            AppToolbarConfiguration.Changed += OnDestinationConfigurationChanged;
            _isListeningForDestinations = true;
        }
        await ReloadHomeButtonsAsync();
        if (!_isListeningForPoints)
        {
            _points.PointsChanged += HandlePointsChanged;
            _isListeningForPoints = true;
        }
        _mustCallExpanded = Preferences.Get(MustCallExpandedPreferenceKey, false);
        await _clientDb.ExpireOverdueLeadsAsync(
            _authService.CurrentUsername ?? "");
        await _backup.AutoBackupAsync("login");
        await RefreshHomeDataAsync();
        var saleMigration = await new SalesService(_clientDb).TakeMigrationNoticeAsync();
        if (saleMigration != null)
            await DisplayAlert(AppStrings.SalesTitle,
                AppStrings.SaleMigrationResult(saleMigration.ConductCount, saleMigration.LinkedArchiveCount),
                AppStrings.Ok);
        await AutoArchiveReviewFlow.TryOpenAsync(this, _clientDb,
            _authService.CurrentUsername ?? "");
    }

    protected override void OnDisappearing()
    {
        if (_isListeningForDestinations)
        {
            AppToolbarConfiguration.Changed -= OnDestinationConfigurationChanged;
            _isListeningForDestinations = false;
        }
        if (_isListeningForPoints)
        {
            _points.PointsChanged -= HandlePointsChanged;
            _isListeningForPoints = false;
        }
        base.OnDisappearing();
    }

    private async void HandlePointsChanged(string username)
    {
        if (username != (_authService.CurrentUsername ?? "") || !_isListeningForPoints)
            return;
        await MainThread.InvokeOnMainThreadAsync(RefreshPointsAsync);
    }

}
