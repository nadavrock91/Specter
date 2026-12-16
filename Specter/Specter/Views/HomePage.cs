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
    private readonly Label _welcomeLabel;
    private readonly Label _todayPointsLabel;
    private readonly Label _yesterdayPointsLabel;
    private readonly Label _monthAverageLabel;
    private readonly PointsChart _pointsChart;
    private readonly Button _quickCallButton;
    private readonly Button _openPointsButton;
    private Label _lblLeadTotal = null!;
    private Label _lblLeadToday = null!;
    private Label _lblLead1d = null!;
    private Label _lblLead3d = null!;
    private Label _lblLead4to6d = null!;
    private Label _lblLead7dPlus = null!;
    private Label _lblLeadTodayCaption = null!;
    private Label _lblLead1dCaption = null!;
    private Label _lblLead3dCaption = null!;
    private Label _lblLead4to6dCaption = null!;
    private Label _lblLead7dPlusCaption = null!;
    private readonly Label[] _compactLeadCounts = new Label[5];
    private readonly Label[] _compactLeadCaptions = new Label[5];
    private int _leadTotal;
    private BoxView _barLeadToday = null!;
    private BoxView _barLead1d = null!;
    private BoxView _barLead3d = null!;
    private BoxView _barLead4to6d = null!;
    private BoxView _barLead7dPlus = null!;
    private static readonly LeadAgingBucket[] AgingBuckets =
    [
        LeadAgingBucket.Today,
        LeadAgingBucket.OneDay,
        LeadAgingBucket.TwoToThreeDays,
        LeadAgingBucket.FourToSixDays,
        LeadAgingBucket.SevenOrMoreDays
    ];
    private readonly Button _logoutButton;
    private readonly Button _clientsBtn;
    private readonly Button _langToggleBtn;
    private Button _calendarBtn = null!;
    private Button _archivedBtn = null!;
    private Button _expiredBtn = null!;
    private Button _statsBtn = null!;
    private Button _shiftChecklistBtn = null!;
    private Button _logObjectionsBtn = null!;
    private Button _objectionsBtn = null!;
    private Button _lookoutsBtn = null!;
    private Button _settingsBtn = null!;
    private Button _privacyBtn = null!;
    private readonly Label _queueHeading;
    private readonly VerticalStackLayout _queueList;
    private readonly Button _openQueueButton;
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
        PointsService points)
    {
        _authService = authService;
        _backup = backup;
        _clientDb = clientDb;
        _stylePresets = stylePresets;
        _points = points;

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
        _openPointsButton.Clicked += async (_, _) => await Navigation.PushAsync(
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

        _welcomeLabel = new Label
        {
            FontSize = 28,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };

        _logoutButton = new Button();
        _logoutButton.Clicked += OnLogoutClicked;

        _clientsBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _clientsBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(
                new ClientsPage(_authService, _clientDb));

        _calendarBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _calendarBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(
                new CalendarPage(_clientDb, _authService.CurrentUsername));

        _archivedBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _archivedBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(
                new ArchivedClientsPage(_clientDb, _authService.CurrentUsername));

        _expiredBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#6D4C41"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _expiredBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(
                new ExpiredClientsPage(_clientDb, _authService.CurrentUsername));

        _statsBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _statsBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(
                new StatsPage(_clientDb, _authService.CurrentUsername ?? ""));

        _shiftChecklistBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _shiftChecklistBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(new ShiftChecklistPage(
                _clientDb, _stylePresets, _authService.CurrentUsername ?? ""));

        _logObjectionsBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#2E7D32"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 56,
            FontAttributes = FontAttributes.Bold,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _logObjectionsBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(new LogObjectionsPage(
                _clientDb, _authService.CurrentUsername ?? ""));

        _objectionsBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _objectionsBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(new ObjectionsPage(
                _clientDb, _authService.CurrentUsername ?? ""));

        _lookoutsBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _lookoutsBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(new LookoutsPage(
                _clientDb, _authService.CurrentUsername ?? ""));

        _settingsBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _settingsBtn.Clicked += async (_, _) =>
            await Navigation.PushAsync(new SettingsPage(
                _stylePresets, _clientDb, _authService.CurrentUsername ?? ""));

        _langToggleBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 40,
            Margin = new Thickness(0, 8, 0, 0)
        };
        _langToggleBtn.Clicked += (_, _) =>
        {
            AppStrings.Toggle();
        };

        _privacyBtn = new Button
        {
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 40,
            Margin = new Thickness(0, 4, 0, 0)
        };
        _privacyBtn.Clicked += (_, _) => AppStrings.TogglePrivacy();

        _lblLeadTotal = new Label
        {
            Text = AppStrings.ActiveLeadsTotal(0),
            FontSize = 24,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#212121"),
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center
        };
        _lblLeadToday = CreateLeadNumberLabel();
        _lblLead1d = CreateLeadNumberLabel();
        _lblLead3d = CreateLeadNumberLabel();
        _lblLead4to6d = CreateLeadNumberLabel();
        _lblLead7dPlus = CreateLeadNumberLabel();

        static Label CreateLeadNumberLabel() => AppLayout.KeepLeftToRight(new Label
        {
            Text = "0",
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#212121"),
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Fill
        });

        static BoxView CreateLeadBar(string color) => new()
        {
            WidthRequest = 42,
            HeightRequest = 50,
            CornerRadius = 4,
            Color = Color.FromArgb(color),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End
        };

        _barLeadToday = CreateLeadBar("#4CAF50");
        _barLead1d = CreateLeadBar("#FFD54F");
        _barLead3d = CreateLeadBar("#FF7043");
        _barLead4to6d = CreateLeadBar("#EF5350");
        _barLead7dPlus = CreateLeadBar("#9E9E9E");

        VerticalStackLayout CreateLeadBucket(
            Label numberLabel,
            Label captionLabel,
            BoxView colorBlock,
            LeadAgingBucket bucket)
        {
            var layout = new VerticalStackLayout
            {
                WidthRequest = 60,
                Spacing = 6,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    numberLabel,
                    new Grid
                    {
                        HeightRequest = 60,
                        HorizontalOptions = LayoutOptions.Center,
                        Children = { colorBlock }
                    },
                    captionLabel
                }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await Navigation.PushAsync(
                new ClientsPage(_authService, _clientDb, bucket));
            layout.GestureRecognizers.Add(tap);
            return layout;
        }

        static Label CreateCaptionLabel() => new()
        {
            FontSize = 12,
            TextColor = Color.FromArgb("#666666"),
            HorizontalTextAlignment = TextAlignment.Center
        };

        _lblLeadTodayCaption = CreateCaptionLabel();
        _lblLead1dCaption = CreateCaptionLabel();
        _lblLead3dCaption = CreateCaptionLabel();
        _lblLead4to6dCaption = CreateCaptionLabel();
        _lblLead7dPlusCaption = CreateCaptionLabel();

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
            tap.Tapped += async (_, _) => await Navigation.PushAsync(
                new ClientsPage(_authService, _clientDb, bucket));
            tile.GestureRecognizers.Add(tap);
            compactAgingRow.Add(tile, index, 0);
        }

        var leadStatsSection = new VerticalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(0, 8, 0, 12),
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                _lblLeadTotal,
                new HorizontalStackLayout
                {
                    Spacing = 4,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        CreateLeadBucket(_lblLeadToday, _lblLeadTodayCaption, _barLeadToday, LeadAgingBucket.Today),
                        CreateLeadBucket(_lblLead1d, _lblLead1dCaption, _barLead1d, LeadAgingBucket.OneDay),
                        CreateLeadBucket(_lblLead3d, _lblLead3dCaption, _barLead3d, LeadAgingBucket.TwoToThreeDays),
                        CreateLeadBucket(_lblLead4to6d, _lblLead4to6dCaption, _barLead4to6d, LeadAgingBucket.FourToSixDays),
                        CreateLeadBucket(_lblLead7dPlus, _lblLead7dPlusCaption, _barLead7dPlus, LeadAgingBucket.SevenOrMoreDays)
                    }
                }
            }
        };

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

        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(30),
                Spacing = 20,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    pointsSection,
                    _welcomeLabel,
                    leadStatsSection,
                    _clientsBtn,
                    _calendarBtn,
                    _archivedBtn,
                    _expiredBtn,
                    _lookoutsBtn,
                    _statsBtn,
                    _shiftChecklistBtn,
                    _logObjectionsBtn,
                    _objectionsBtn,
                    _settingsBtn,
                    _logoutButton,
                    _langToggleBtn,
                    _privacyBtn,
                    queueSection
                }
            }
        };

        ApplyLocalizedStrings();
    }

    private async Task RefreshHomeDataAsync()
    {
        var username = _authService.CurrentUsername ?? "";
        var clients = await _clientDb.GetActiveClientsAsync(username);
        _dueClients = await _clientDb.GetDueClientsAsync(username);
        int total = clients.Count;
        _leadTotal = total;
        var counts = Enum.GetValues<LeadAgingBucket>()
            .ToDictionary(bucket => bucket, _ => 0);
        foreach (var c in clients)
            counts[ClientDatabaseService.GetLeadAging(c).Bucket]++;
        int today = counts[LeadAgingBucket.Today];
        int d1 = counts[LeadAgingBucket.OneDay];
        int d3 = counts[LeadAgingBucket.TwoToThreeDays];
        int d4to6 = counts[LeadAgingBucket.FourToSixDays];
        int d7plus = counts[LeadAgingBucket.SevenOrMoreDays];
        _lblLeadTotal.Text = AppStrings.ActiveLeadsTotal(total);
        _lblLeadToday.Text = today.ToString();
        _lblLead1d.Text = d1.ToString();
        _lblLead3d.Text = d3.ToString();
        _lblLead4to6d.Text = d4to6.ToString();
        _lblLead7dPlus.Text = d7plus.ToString();
        for (int index = 0; index < AgingBuckets.Length; index++)
            _compactLeadCounts[index].Text = counts[AgingBuckets[index]].ToString();

        int max = Math.Max(1, counts.Values.Max());
        _barLeadToday.HeightRequest = Math.Max(8, (int)(today / (double)max * 60));
        _barLead1d.HeightRequest = Math.Max(8, (int)(d1 / (double)max * 60));
        _barLead3d.HeightRequest = Math.Max(8, (int)(d3 / (double)max * 60));
        _barLead4to6d.HeightRequest = Math.Max(8, (int)(d4to6 / (double)max * 60));
        _barLead7dPlus.HeightRequest = Math.Max(8, (int)(d7plus / (double)max * 60));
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
                    () => ArchiveFlow.RunAsync(this, _clientDb, client))));
        }
    }

    private async Task OpenQueueAsync()
    {
        if (_isOpeningQueue) return;
        _isOpeningQueue = true;
        _openQueueButton.IsEnabled = false;
        try
        {
            await Navigation.PushAsync(new TodayQueuePage(
                _clientDb, _authService.CurrentUsername ?? ""));
        }
        finally
        {
            _openQueueButton.IsEnabled = true;
            _isOpeningQueue = false;
        }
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
        _logoutButton.Text = AppStrings.Logout;
        _clientsBtn.Text = AppStrings.ClientsBtn;
        _calendarBtn.Text = AppStrings.CalendarBtn;
        _archivedBtn.Text = AppStrings.ArchivedBtn;
        _expiredBtn.Text = AppStrings.ExpiredBtn;
        _statsBtn.Text = AppStrings.StatsTitle;
        _shiftChecklistBtn.Text = AppStrings.ShiftChecklistButton;
        _logObjectionsBtn.Text = AppStrings.LogObjectionsButton;
        _objectionsBtn.Text = AppStrings.ObjectionsButton;
        _lookoutsBtn.Text = AppStrings.LookoutsButton;
        _settingsBtn.Text = AppStrings.SettingsButton;
        _langToggleBtn.Text = AppStrings.ToggleLang;
        _privacyBtn.Text = AppStrings.PrivacyMode ? AppStrings.PrivacyOn : AppStrings.PrivacyOff;
        _lblLeadTodayCaption.Text = AppStrings.Today;
        _lblLead1dCaption.Text = AppStrings.OneDay;
        _lblLead3dCaption.Text = AppStrings.TwoToThreeDays;
        _lblLead4to6dCaption.Text = AppStrings.FourToSixDays;
        _lblLead7dPlusCaption.Text = AppStrings.SevenDaysPlus;
        for (int index = 0; index < AgingBuckets.Length; index++)
            _compactLeadCaptions[index].Text = AppStrings.LeadAgingBucketTitle(AgingBuckets[index]);
        _lblLeadTotal.Text = AppStrings.ActiveLeadsTotal(_leadTotal);
        RenderPoints();
        RenderTodayQueue();
    }

    protected override Task RefreshPrivacyContentAsync()
    {
        RenderTodayQueue();
        return Task.CompletedTask;
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await RefreshHomeDataAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_isListeningForPoints)
        {
            _points.PointsChanged += HandlePointsChanged;
            _isListeningForPoints = true;
        }
        await _clientDb.ExpireOverdueLeadsAsync(
            _authService.CurrentUsername ?? "");
        await _clientDb.AutoArchiveInactiveLeadsAsync(
            _authService.CurrentUsername ?? "");
        await _backup.AutoBackupAsync("login");
        await RefreshHomeDataAsync();
    }

    protected override void OnDisappearing()
    {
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

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        await _backup.AutoBackupAsync("logout");
        await _authService.Logout();
        await Shell.Current.GoToAsync("//login");
    }
}
