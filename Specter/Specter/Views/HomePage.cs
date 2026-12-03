using Specter.Services;

namespace Specter.Views;

public class HomePage : ContentPage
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
    private BoxView _barLeadToday = null!;
    private BoxView _barLead1d = null!;
    private BoxView _barLead3d = null!;
    private BoxView _barLead7dPlus = null!;
    private readonly Button _logoutButton;
    private readonly Button _clientsBtn;
    private readonly Button _langToggleBtn;
    private Button _calendarBtn = null!;
    private Button _archivedBtn = null!;
    private Button _statsBtn = null!;
    private Button _privacyBtn = null!;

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

        _lblLeadTotal = new Label
        {
            Text = "0 Calls",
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
            string caption,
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
                new Label
                {
                    Text = caption,
                    FontSize = 12,
                    TextColor = Color.FromArgb("#666666"),
                    HorizontalTextAlignment = TextAlignment.Center
                }
            }
        };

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
                        CreateLeadBucket(_lblLeadToday, "Today", _barLeadToday),
                        CreateLeadBucket(_lblLead1d, "1d", _barLead1d),
                        CreateLeadBucket(_lblLead3d, "3d", _barLead3d),
                        CreateLeadBucket(_lblLead7dPlus, "7d+", _barLead7dPlus)
                    }
                }
            }
        };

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
                _statsBtn,
                _logoutButton,
                _langToggleBtn,
                _privacyBtn
            }
        };

        AppStrings.LanguageChanged += ApplyStrings;
        ApplyStrings();
    }

    private async Task RefreshLeadStatsAsync()
    {
        var username = _authService.CurrentUsername ?? "";
        var clients = await _clientDb.GetActiveClientsAsync(username);
        int total = clients.Count;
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
        _lblLeadTotal.Text = $"{total} Calls";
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

    private void ApplyStrings()
    {
        Title = AppStrings.HomeTitle;
        _welcomeLabel.Text = AppStrings.Welcome(_authService.CurrentUsername ?? "");
        _comingSoonLabel.Text = AppStrings.ComingSoon;
        _logoutButton.Text = AppStrings.Logout;
        _clientsBtn.Text = AppStrings.ClientsBtn;
        _calendarBtn.Text = AppStrings.CalendarBtn;
        _archivedBtn.Text = AppStrings.ArchivedBtn;
        _statsBtn.Text = AppStrings.Language == AppLanguage.English ? "Stats" : "סטטיסטיקות";
        _langToggleBtn.Text = AppStrings.ToggleLang;
        _privacyBtn.Text = AppStrings.PrivacyMode ? AppStrings.PrivacyOn : AppStrings.PrivacyOff;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _welcomeLabel.Text = AppStrings.Welcome(_authService.CurrentUsername ?? "");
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
