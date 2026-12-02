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

        _lblLeadTotal = new Label { FontSize = 12, TextColor = Color.FromArgb("#90CAF9") };
        _lblLeadToday = new Label { FontSize = 12, TextColor = Color.FromArgb("#4CAF50") };
        _lblLead1d = new Label { FontSize = 12, TextColor = Color.FromArgb("#FFD54F") };
        _lblLead3d = new Label { FontSize = 12, TextColor = Color.FromArgb("#FF7043") };
        _lblLead7dPlus = new Label { FontSize = 12, TextColor = Color.FromArgb("#888888") };

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(30),
            Spacing = 20,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _welcomeLabel,
                _comingSoonLabel,
                new HorizontalStackLayout
                {
                    Spacing = 12,
                    Padding = new Thickness(0, 0, 0, 4),
                    Children = { _lblLeadTotal, _lblLeadToday, _lblLead1d, _lblLead3d, _lblLead7dPlus }
                },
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
        _lblLeadTotal.Text = AppStrings.Language == AppLanguage.English ? $" {total}" : $" {total}";
        _lblLeadToday.Text = AppStrings.Language == AppLanguage.English ? $"today: {today}" : $"היום: {today}";
        _lblLead1d.Text = AppStrings.Language == AppLanguage.English ? $"1d: {d1}" : $"1י: {d1}";
        _lblLead3d.Text = AppStrings.Language == AppLanguage.English ? $"3d: {d3}" : $"3י: {d3}";
        _lblLead7dPlus.Text = AppStrings.Language == AppLanguage.English ? $"7d+: {d7plus}" : $"7י+: {d7plus}";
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
