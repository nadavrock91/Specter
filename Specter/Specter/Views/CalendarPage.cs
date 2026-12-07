using System.Globalization;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class CalendarPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Label _monthLabel;
    private Label _lblLeadTotal = null!;
    private Label _lblLeadToday = null!;
    private Label _lblLead1d = null!;
    private Label _lblLead3d = null!;
    private Label _lblLead7dPlus = null!;
    private readonly Grid _calendarGrid;
    private readonly List<Label> _dayHeaderLabels = new();
    private int _leadTotal;
    private int _leadToday;
    private int _leadOneDay;
    private int _leadThreeDays;
    private int _leadSevenDaysPlus;
    private DateTime _displayedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public CalendarPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;

        Title = AppStrings.CalendarTitle;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        var previousButton = new Button
        {
            Text = "‹",
            FontSize = 24,
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            WidthRequest = 48
        };
        previousButton.Clicked += async (_, _) => await ChangeMonthAsync(-1);

        var nextButton = new Button
        {
            Text = "›",
            FontSize = 24,
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            WidthRequest = 48
        };
        nextButton.Clicked += async (_, _) => await ChangeMonthAsync(1);

        _monthLabel = new Label
        {
            TextColor = Colors.White,
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

        var topBar = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        topBar.Add(previousButton, 0, 0);
        topBar.Add(_monthLabel, 1, 0);
        topBar.Add(nextButton, 2, 0);

        _calendarGrid = new Grid
        {
            ColumnSpacing = 4,
            RowSpacing = 4
        };
        for (int column = 0; column < 7; column++)
            _calendarGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        _calendarGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (int row = 0; row < 6; row++)
            _calendarGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));

        for (int column = 0; column < 7; column++)
        {
            var dayHeader = new Label
            {
                TextColor = Colors.White,
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center,
                Padding = new Thickness(0, 4)
            };
            _dayHeaderLabels.Add(dayHeader);
            _calendarGrid.Add(dayHeader, column, 0);
        }

        _lblLeadTotal = new Label { FontSize = 12, TextColor = Color.FromArgb("#90CAF9") };
        _lblLeadToday = new Label { FontSize = 12, TextColor = Color.FromArgb("#4CAF50") };
        _lblLead1d = new Label { FontSize = 12, TextColor = Color.FromArgb("#FFD54F") };
        _lblLead3d = new Label { FontSize = 12, TextColor = Color.FromArgb("#FF7043") };
        _lblLead7dPlus = new Label { FontSize = 12, TextColor = Color.FromArgb("#888888") };

        var statsStrip = new HorizontalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(0, 0, 0, 4),
            Children = { _lblLeadTotal, _lblLeadToday, _lblLead1d, _lblLead3d, _lblLead7dPlus }
        };
        var calendarScroll = new ScrollView
        {
            Content = _calendarGrid,
            Orientation = ScrollOrientation.Vertical
        };

        Content = new Grid
        {
            Padding = new Thickness(16),
            RowSpacing = 12,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            },
            Children =
            {
                topBar,
                statsStrip,
                calendarScroll
            }
        };
        Grid.SetRow(statsStrip, 1);
        Grid.SetRow(calendarScroll, 2);
        ApplyLocalizedStrings();
    }

    private async Task RefreshLeadStatsAsync()
    {
        var clients = await _clientDb.GetActiveClientsAsync(_username);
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
        _leadTotal = total;
        _leadToday = today;
        _leadOneDay = d1;
        _leadThreeDays = d3;
        _leadSevenDaysPlus = d7plus;
        ApplyLeadStatsStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadMonthAsync();
    }

    private async Task ChangeMonthAsync(int monthOffset)
    {
        _displayedMonth = _displayedMonth.AddMonths(monthOffset);
        await LoadMonthAsync();
    }

    private async Task LoadMonthAsync()
    {
        await RefreshLeadStatsAsync();
        _monthLabel.Text = _displayedMonth.ToString("MMMM yyyy",
            AppStrings.Language == AppLanguage.English
                ? CultureInfo.GetCultureInfo("en-US")
                : CultureInfo.GetCultureInfo("he-IL"));

        DateTime firstOfMonth = new(_displayedMonth.Year, _displayedMonth.Month, 1);
        DateTime firstVisibleDate = firstOfMonth.AddDays(-(int)firstOfMonth.DayOfWeek);
        DateTime lastVisibleDate = firstVisibleDate.AddDays(41);

        var conn = await _clientDb.GetConnectionAsync();
        var allScheduledClients = await conn.Table<Client>()
            .Where(c => c.Username == _username && c.ScheduledDate != null)
            .ToListAsync();
        var clients = allScheduledClients
            .Where(c => c.ScheduledDate!.Value.Date >= firstVisibleDate.Date &&
                        c.ScheduledDate.Value.Date <= lastVisibleDate.Date)
            .ToList();

        while (_calendarGrid.Children.Count > 7)
            _calendarGrid.Children.RemoveAt(_calendarGrid.Children.Count - 1);

        for (int index = 0; index < 42; index++)
        {
            DateTime date = firstVisibleDate.AddDays(index);
            var clientsForDate = clients
                .Where(c => c.ScheduledDate!.Value.Date == date.Date)
                .OrderBy(c => c.Name)
                .ToList();

            var cellContent = new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new Label
                    {
                        Text = date.Day.ToString(CultureInfo.InvariantCulture),
                        TextColor = date.Month == _displayedMonth.Month
                            ? Colors.White
                            : Color.FromArgb("#555555"),
                        FontSize = 12,
                        HorizontalTextAlignment = TextAlignment.Start
                    }
                }
            };

            foreach (var client in clientsForDate)
            {
                cellContent.Children.Add(new Frame
                {
                    BackgroundColor = Color.FromArgb("#1565C0"),
                    CornerRadius = 4,
                    Padding = new Thickness(2),
                    HasShadow = false,
                    Content = new Label
                    {
                        Text = $"{client.ClosingChance}% - {client.Title}",
                        TextColor = Colors.White,
                        FontSize = 11,
                        LineBreakMode = LineBreakMode.TailTruncation
                    }
                });
            }

            var dayCell = new Frame
            {
                BackgroundColor = Color.FromArgb("#24243A"),
                BorderColor = date.Date == DateTime.Today
                    ? Color.FromArgb("#4A90D9")
                    : Colors.Transparent,
                CornerRadius = 4,
                Padding = new Thickness(5),
                HasShadow = false,
                MinimumHeightRequest = 85,
                Content = cellContent
            };

            if (clientsForDate.Count > 0)
            {
                var tapGesture = new TapGestureRecognizer();
                tapGesture.Tapped += async (_, _) =>
                    await Navigation.PushAsync(BuildClientsForDatePage(date, clientsForDate, _clientDb));
                dayCell.GestureRecognizers.Add(tapGesture);
            }

            int row = index / 7 + 1;
            int column = index % 7;
            _calendarGrid.Add(dayCell, column, row);
        }
    }

    private ContentPage BuildClientsForDatePage(DateTime date, List<Client> clients,
        ClientDatabaseService clientDb)
        => new ClientsForDatePage(date, clients, clientDb);

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.CalendarTitle;
        var headers = AppStrings.DayHeaders;
        for (int index = 0; index < _dayHeaderLabels.Count; index++)
            _dayHeaderLabels[index].Text = headers[index];

        _monthLabel.Text = _displayedMonth.ToString("MMMM yyyy",
            AppStrings.Language == AppLanguage.English
                ? CultureInfo.GetCultureInfo("en-US")
                : CultureInfo.GetCultureInfo("he-IL"));
        ApplyLeadStatsStrings();
    }

    private void ApplyLeadStatsStrings()
    {
        _lblLeadTotal.Text = AppStrings.LeadTotal(_leadTotal);
        _lblLeadToday.Text = AppStrings.LeadToday(_leadToday);
        _lblLead1d.Text = AppStrings.LeadOneDay(_leadOneDay);
        _lblLead3d.Text = AppStrings.LeadThreeDays(_leadThreeDays);
        _lblLead7dPlus.Text = AppStrings.LeadSevenDaysPlus(_leadSevenDaysPlus);
    }

    private sealed class ClientsForDatePage : LocalizedContentPage
    {
        private readonly List<Button> _archiveButtons = new();
        private readonly List<Button> _postponeButtons = new();

        public ClientsForDatePage(DateTime date, List<Client> clients, ClientDatabaseService clientDb)
        {
            var list = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 10
            };

            foreach (var client in clients)
            {
                var archiveBtn = new Button
                {
                    Text = AppStrings.Archive,
                    FontSize = 11,
                    HeightRequest = 28,
                    BackgroundColor = Color.FromArgb("#424242"),
                    TextColor = Color.FromArgb("#AAAAAA"),
                    CornerRadius = 6
                };
                _archiveButtons.Add(archiveBtn);

                var postponeBtn = new Button
                {
                    Text = AppStrings.Postpone,
                    FontSize = 11,
                    HeightRequest = 28,
                    BackgroundColor = Color.FromArgb("#424242"),
                    TextColor = Color.FromArgb("#AAAAAA"),
                    CornerRadius = 6
                };
                _postponeButtons.Add(postponeBtn);

                var scheduledDateLabel = new Label
                {
                    Text = "",
                    TextColor = Color.FromArgb("#90CAF9"),
                    FontSize = 12
                };

                var actionButtons = new HorizontalStackLayout
                {
                    Spacing = 8,
                    HorizontalOptions = LayoutOptions.End,
                    Children =
                    {
                        archiveBtn,
                        postponeBtn
                    }
                };

                var clientFrame = new Frame
                {
                    BackgroundColor = Color.FromArgb("#2A2A3E"),
                    CornerRadius = 8,
                    Padding = new Thickness(12),
                    HasShadow = false,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 5,
                        Children =
                        {
                            new Label
                            {
                                Text = $"{client.ClosingChance}% - {client.Title}",
                                TextColor = Colors.White,
                                FontSize = 16,
                                FontAttributes = FontAttributes.Bold
                            },
                            new Label { Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.PhoneNumber) : client.PhoneNumber, TextColor = Color.FromArgb("#90CAF9") },
                            new Label { Text = client.ClientNumber, TextColor = Color.FromArgb("#CCCCCC") },
                            new Label { Text = client.Notes, TextColor = Color.FromArgb("#CCCCCC") },
                            scheduledDateLabel,
                            actionButtons
                        }
                    }
                };

                archiveBtn.Clicked += async (_, _) =>
                {
                    if (!await ArchiveFlow.RunAsync(this, clientDb, client)) return;
                    list.Children.Remove(clientFrame);
                    if (list.Children.Count == 0)
                        await Navigation.PopAsync();
                };

                postponeBtn.Clicked += async (_, _) =>
                {
                    string yes = AppStrings.Yes;
                    string no = AppStrings.No;
                    string? called = await DisplayActionSheet(
                        AppStrings.DidYouCall,
                        AppStrings.Cancel,
                        null,
                        yes,
                        no);
                    if (called == null || called == AppStrings.Cancel) return;

                    if (called == yes)
                    {
                        client.CallAttemptCount += 1;
                        client.CallAttemptCount = await clientDb.LogCallAttemptAsync(client.Id, client.Username);
                    }

                    string pickDate = AppStrings.PickDate;
                    string oneDay = AppStrings.PostponeOneDay;
                    string threeDays = AppStrings.PostponeThreeDays;
                    string sevenDays = AppStrings.PostponeSevenDays;
                    string thirtyDays = AppStrings.PostponeThirtyDays;
                    string? interval = await DisplayActionSheet(
                        AppStrings.PostponeBy,
                        AppStrings.Cancel,
                        null,
                        oneDay,
                        threeDays,
                        sevenDays,
                        thirtyDays,
                        pickDate);
                    if (interval == null || interval == AppStrings.Cancel) return;

                    DateTime? newDate = interval switch
                    {
                        _ when interval == oneDay => DateTime.Today.AddDays(1),
                        _ when interval == threeDays => DateTime.Today.AddDays(3),
                        _ when interval == sevenDays => DateTime.Today.AddDays(7),
                        _ when interval == thirtyDays => DateTime.Today.AddDays(30),
                        _ when interval == pickDate => await FollowUpDatePickerPage.PickAsync(Navigation, () => AppStrings.PickDate),
                        _ => null
                    };
                    if (newDate == null) return;

                    client.ScheduledDate = newDate.Value.Date;
                    await clientDb.SaveClientAsync(client);
                    scheduledDateLabel.Text = newDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                    list.Children.Remove(clientFrame);
                    if (list.Children.Count == 0)
                        await Navigation.PopAsync();
                };

                list.Children.Add(clientFrame);
            }

            Title = date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            BackgroundColor = Color.FromArgb("#1A1A2E");
            Content = new ScrollView { Content = list };
        }

        protected override void ApplyLocalizedStrings()
        {
            foreach (var button in _archiveButtons)
                button.Text = AppStrings.Archive;
            foreach (var button in _postponeButtons)
                button.Text = AppStrings.Postpone;
        }
    }
}
