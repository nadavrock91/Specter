using Specter.Services;

namespace Specter.Views;

public class HomePage : LocalizedContentPage
{
    private readonly AuthService _authService;
    private readonly BackupService _backup;
    private readonly ClientDatabaseService _clientDb;
    private readonly Label _welcomeLabel;
    private readonly Label _comingSoonLabel;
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
    private Button _privacyBtn = null!;
    private Label _calendarExpiryLabel = null!;
    private Label _calendarExpiryStatusLabel = null!;
    private Switch _calendarExpirySwitch = null!;
    private Entry _calendarExpiryDaysEntry = null!;

    public HomePage(
        AuthService authService,
        BackupService backup,
        ClientDatabaseService clientDb)
    {
        _authService = authService;
        _backup = backup;
        _clientDb = clientDb;

        _welcomeLabel = new Label
        {
            FontSize = 28,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };

        _comingSoonLabel = new Label
        {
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

        var calendarExpiryPreference =
            CalendarLeadExpiryService.GetPreference();
        _calendarExpiryLabel = new Label
        {
            FontSize = 14,
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        };
        _calendarExpiryStatusLabel = new Label
        {
            FontSize = 12,
            TextColor = Color.FromArgb("#AAAAAA"),
            VerticalTextAlignment = TextAlignment.Center
        };
        _calendarExpiryDaysEntry = new Entry
        {
            Text = calendarExpiryPreference.Days.ToString(),
            Keyboard = Keyboard.Numeric,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            HorizontalTextAlignment = TextAlignment.End,
            WidthRequest = 90,
            IsEnabled = calendarExpiryPreference.ExpireOverdueLeads
        };
        _calendarExpiryDaysEntry.Completed += OnCalendarExpiryDaysCommitted;
        _calendarExpiryDaysEntry.Unfocused += OnCalendarExpiryDaysCommitted;

        _calendarExpirySwitch = new Switch
        {
            IsToggled = calendarExpiryPreference.ExpireOverdueLeads,
            VerticalOptions = LayoutOptions.Center
        };
        _calendarExpirySwitch.Toggled += OnCalendarExpiryToggled;

        var calendarExpiryHeader = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        calendarExpiryHeader.Add(_calendarExpiryLabel, 0, 0);
        calendarExpiryHeader.Add(_calendarExpirySwitch, 1, 0);

        var calendarExpirySection = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    calendarExpiryHeader,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        HorizontalOptions = LayoutOptions.End,
                        Children =
                        {
                            _calendarExpiryStatusLabel,
                            _calendarExpiryDaysEntry
                        }
                    }
                }
            }
        };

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

        static VerticalStackLayout CreateLeadBucket(
            Label numberLabel,
            Label captionLabel,
            BoxView colorBlock) => new()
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
                        CreateLeadBucket(_lblLeadToday, _lblLeadTodayCaption, _barLeadToday),
                        CreateLeadBucket(_lblLead1d, _lblLead1dCaption, _barLead1d),
                        CreateLeadBucket(_lblLead3d, _lblLead3dCaption, _barLead3d),
                        CreateLeadBucket(_lblLead7dPlus, _lblLead7dPlusCaption, _barLead7dPlus)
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
                    _welcomeLabel,
                    _comingSoonLabel,
                    leadStatsSection,
                    _clientsBtn,
                    _calendarBtn,
                    _archivedBtn,
                    _expiredBtn,
                    _statsBtn,
                    _logoutButton,
                    _langToggleBtn,
                    _privacyBtn,
                    calendarExpirySection
                }
            }
        };

        ApplyLocalizedStrings();
    }

    private async Task RefreshLeadStatsAsync()
    {
        var username = _authService.CurrentUsername ?? "";
        var clients = await _clientDb.GetActiveClientsAsync(username);
        int total = clients.Count;
        _leadTotal = total;
        int today = 0, d1 = 0, d3 = 0, d7plus = 0;
        foreach (var c in clients)
        {
            if (!c.LastCalledDate.HasValue) { d7plus++; continue; }
            int days = (int)(DateTime.UtcNow - c.LastCalledDate.Value).TotalDays;
            if (days == 0) today++;
            else if (days == 1) d1++;
            else if (days <= 3) d3++;
            else d7plus++;
        }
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
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.HomeTitle;
        _welcomeLabel.Text = AppStrings.Welcome(_authService.CurrentUsername ?? "");
        _comingSoonLabel.Text = AppStrings.ComingSoon;
        _logoutButton.Text = AppStrings.Logout;
        _clientsBtn.Text = AppStrings.ClientsBtn;
        _calendarBtn.Text = AppStrings.CalendarBtn;
        _archivedBtn.Text = AppStrings.ArchivedBtn;
        _expiredBtn.Text = AppStrings.ExpiredBtn;
        _statsBtn.Text = AppStrings.StatsTitle;
        _langToggleBtn.Text = AppStrings.ToggleLang;
        _privacyBtn.Text = AppStrings.PrivacyMode ? AppStrings.PrivacyOn : AppStrings.PrivacyOff;
        _calendarExpiryLabel.Text = AppStrings.ExpireOverdueCalendarLeads;
        UpdateCalendarExpiryStatus();
        _lblLeadTodayCaption.Text = AppStrings.Today;
        _lblLead1dCaption.Text = AppStrings.OneDay;
        _lblLead3dCaption.Text = AppStrings.ThreeDays;
        _lblLead7dPlusCaption.Text = AppStrings.SevenDaysPlus;
        _lblLeadTotal.Text = AppStrings.CallsTotal(_leadTotal);
    }

    private void OnCalendarExpiryToggled(object? sender, ToggledEventArgs e)
    {
        CalendarLeadExpiryService.SetEnabled(e.Value);
        _calendarExpiryDaysEntry.IsEnabled = e.Value;
        UpdateCalendarExpiryStatus();
    }

    private void OnCalendarExpiryDaysCommitted(object? sender, EventArgs e)
    {
        int days = int.TryParse(_calendarExpiryDaysEntry.Text, out int parsedDays)
            ? Math.Clamp(parsedDays, 0, 36500)
            : CalendarLeadExpiryPreference.Default.Days;
        CalendarLeadExpiryService.SetDays(days);
        _calendarExpiryDaysEntry.Text = days.ToString();
        UpdateCalendarExpiryStatus();
    }

    private void UpdateCalendarExpiryStatus()
    {
        var preference = CalendarLeadExpiryService.GetPreference();
        _calendarExpiryStatusLabel.Text = preference.ExpireOverdueLeads
            ? AppStrings.CalendarLeadExpiryOn(preference.Days)
            : AppStrings.CalendarLeadExpiryOff;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _clientDb.ExpireOverdueLeadsAsync(
            _authService.CurrentUsername ?? "");
        await _backup.AutoBackupAsync("login");
        await RefreshLeadStatsAsync();
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        await _backup.AutoBackupAsync("logout");
        await _authService.Logout();
        await Shell.Current.GoToAsync("//login");
    }
}
