using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class HomePage : LocalizedContentPage
{
    private readonly AuthService _authService;
    private readonly BackupService _backup;
    private readonly ClientDatabaseService _clientDb;
    private readonly StylePresetService _stylePresets;
    private readonly Label _welcomeLabel;
    private Label _lblLeadTotal = null!;
    private Label _lblLeadToday = null!;
    private Label _lblLead1d = null!;
    private Label _lblLead3d = null!;
    private Label _lblLead7dPlus = null!;
    private Label _lblLeadTodayCaption = null!;
    private Label _lblLead1dCaption = null!;
    private Label _lblLead3dCaption = null!;
    private Label _lblLead7dPlusCaption = null!;
    private int _leadTotal;
    private BoxView _barLeadToday = null!;
    private BoxView _barLead1d = null!;
    private BoxView _barLead3d = null!;
    private BoxView _barLead7dPlus = null!;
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
    private List<Client> _dueClients = new();
    private bool _isQueueActionRunning;

    public HomePage(
        AuthService authService,
        BackupService backup,
        ClientDatabaseService clientDb,
        StylePresetService stylePresets)
    {
        _authService = authService;
        _backup = backup;
        _clientDb = clientDb;
        _stylePresets = stylePresets;

        _queueHeading = new Label
        {
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };
        _queueList = new VerticalStackLayout { Spacing = 8 };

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
            Text = AppStrings.CallsTotal(0),
            FontSize = 24,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#212121"),
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center
        };
        _lblLeadToday = CreateLeadNumberLabel();
        _lblLead1d = CreateLeadNumberLabel();
        _lblLead3d = CreateLeadNumberLabel();
        _lblLead7dPlus = CreateLeadNumberLabel();

        static Label CreateLeadNumberLabel() => new()
        {
            Text = "0",
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#212121"),
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Fill
        };

        static BoxView CreateLeadBar(string color) => new()
        {
            WidthRequest = 60,
            HeightRequest = 50,
            CornerRadius = 4,
            Color = Color.FromArgb(color),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End
        };

        _barLeadToday = CreateLeadBar("#4CAF50");
        _barLead1d = CreateLeadBar("#FFD54F");
        _barLead3d = CreateLeadBar("#FF5252");
        _barLead7dPlus = CreateLeadBar("#9E9E9E");

        VerticalStackLayout CreateLeadBucket(
            Label numberLabel,
            Label captionLabel,
            BoxView colorBlock,
            LeadAgingBucket bucket)
        {
            var layout = new VerticalStackLayout
            {
                WidthRequest = 80,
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
        _lblLead7dPlusCaption = CreateCaptionLabel();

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
                    Spacing = 24,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        CreateLeadBucket(_lblLeadToday, _lblLeadTodayCaption, _barLeadToday, LeadAgingBucket.Today),
                        CreateLeadBucket(_lblLead1d, _lblLead1dCaption, _barLead1d, LeadAgingBucket.OneDay),
                        CreateLeadBucket(_lblLead3d, _lblLead3dCaption, _barLead3d, LeadAgingBucket.TwoToThreeDays),
                        CreateLeadBucket(_lblLead7dPlus, _lblLead7dPlusCaption, _barLead7dPlus, LeadAgingBucket.FourOrMoreDays)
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
                _queueList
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
                    _welcomeLabel,
                    leadStatsSection,
                    queueSection,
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
                    _privacyBtn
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
        DateTime nowUtc = DateTime.UtcNow;
        foreach (var c in clients)
            counts[ClientDatabaseService.GetLeadAgingBucket(c, nowUtc)]++;
        int today = counts[LeadAgingBucket.Today];
        int d1 = counts[LeadAgingBucket.OneDay];
        int d3 = counts[LeadAgingBucket.TwoToThreeDays];
        int d7plus = counts[LeadAgingBucket.FourOrMoreDays];
        _lblLeadTotal.Text = AppStrings.CallsTotal(total);
        _lblLeadToday.Text = today.ToString();
        _lblLead1d.Text = d1.ToString();
        _lblLead3d.Text = d3.ToString();
        _lblLead7dPlus.Text = d7plus.ToString();

        int max = Math.Max(1, Math.Max(Math.Max(today, d1), Math.Max(d3, d7plus)));
        _barLeadToday.HeightRequest = Math.Max(8, (int)(today / (double)max * 60));
        _barLead1d.HeightRequest = Math.Max(8, (int)(d1 / (double)max * 60));
        _barLead3d.HeightRequest = Math.Max(8, (int)(d3 / (double)max * 60));
        _barLead7dPlus.HeightRequest = Math.Max(8, (int)(d7plus / (double)max * 60));
        RenderTodayQueue();
    }

    private void RenderTodayQueue()
    {
        _queueList.Children.Clear();
        if (_dueClients.Count == 0)
        {
            _queueList.Children.Add(new Label
            {
                Text = AppStrings.NothingDueToday,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var client in _dueClients)
            _queueList.Children.Add(CreateQueueCard(client));
    }

    private View CreateQueueCard(Client client)
    {
        DateTime scheduledDate = client.ScheduledDate!.Value.Date;
        int daysOverdue = Math.Max(0, (DateTime.Today - scheduledDate).Days);
        int? daysSinceLastCall = client.LastCalledDate.HasValue
            ? Math.Max(0, (int)(DateTime.UtcNow - client.LastCalledDate.Value).TotalDays)
            : null;

        var logCallButton = CreateQueueButton(AppStrings.LogCall, "#2E7D32");
        logCallButton.Clicked += async (_, _) => await RunQueueActionAsync(async () =>
        {
            await _clientDb.LogCallAttemptAsync(client.Id, client.Username);
            return true;
        });

        var postponeButton = CreateQueueButton(AppStrings.Postpone, "#1565C0");
        postponeButton.Clicked += async (_, _) => await RunQueueActionAsync(
            () => PostponeFlow.RunAsync(this, _clientDb, client));

        var archiveButton = CreateQueueButton(AppStrings.Archive, "#424242");
        archiveButton.Clicked += async (_, _) => await RunQueueActionAsync(
            () => ArchiveFlow.RunAsync(this, _clientDb, client));

        return new Frame
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    new Label
                    {
                        Text = AppStrings.PrivacyMode
                            ? AppStrings.Mask(client.Name)
                            : client.Name,
                        TextColor = Colors.White,
                        FontSize = 16,
                        FontAttributes = FontAttributes.Bold
                    },
                    new Label
                    {
                        Text = client.Title,
                        TextColor = Color.FromArgb("#CCCCCC")
                    },
                    new HorizontalStackLayout
                    {
                        Spacing = 12,
                        Children =
                        {
                            new Label
                            {
                                Text = AppStrings.ClosingChancePercent(client.ClosingChance),
                                TextColor = Color.FromArgb("#90CAF9")
                            },
                            new Label
                            {
                                Text = daysOverdue == 0
                                    ? AppStrings.Today
                                    : AppStrings.DaysOverdue(daysOverdue),
                                TextColor = daysOverdue == 0
                                    ? Color.FromArgb("#4CAF50")
                                    : Color.FromArgb("#FF7043")
                            },
                            new Label
                            {
                                Text = AppStrings.DaysSinceLastCall(daysSinceLastCall),
                                TextColor = Color.FromArgb("#AAAAAA")
                            }
                        }
                    },
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { logCallButton, postponeButton, archiveButton }
                    }
                }
            }
        };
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

    private static Button CreateQueueButton(string text, string backgroundColor) => new()
    {
        Text = text,
        FontSize = 11,
        HeightRequest = 30,
        Padding = new Thickness(8, 0),
        BackgroundColor = Color.FromArgb(backgroundColor),
        TextColor = Colors.White,
        CornerRadius = 6
    };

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
        _lblLead3dCaption.Text = AppStrings.ThreeDays;
        _lblLead7dPlusCaption.Text = AppStrings.SevenDaysPlus;
        _lblLeadTotal.Text = AppStrings.CallsTotal(_leadTotal);
        _queueHeading.Text = AppStrings.TodaysQueue;
        RenderTodayQueue();
    }

    protected override Task RefreshPrivacyContentAsync()
    {
        RenderTodayQueue();
        return Task.CompletedTask;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _clientDb.ExpireOverdueLeadsAsync(
            _authService.CurrentUsername ?? "");
        await _backup.AutoBackupAsync("login");
        await RefreshHomeDataAsync();
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        await _backup.AutoBackupAsync("logout");
        await _authService.Logout();
        await Shell.Current.GoToAsync("//login");
    }
}
