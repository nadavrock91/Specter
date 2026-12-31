using System.Globalization;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class CalendarPage : LocalizedContentPage
{
    private sealed record CalendarDayItem(Client? Lead, SaleRecord? Sale);
    private readonly ClientDatabaseService _clientDb;
    private readonly PointsService _points;
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly Label _monthLabel;
    private readonly Button _previousButton;
    private readonly Button _nextButton;
    private Label _lblLeadTotal = null!;
    private Label _lblLeadToday = null!;
    private Label _lblLead1d = null!;
    private Label _lblLead3d = null!;
    private Label _lblLead4to6d = null!;
    private Label _lblLead7dPlus = null!;
    private readonly Grid _calendarGrid;
    private readonly Button _leadsTab = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Button _salesTab = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Button _noDateSales = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly ScrollView _leadStatsScroll;
    private readonly LeadSelectionBar _monthSelection;
    private readonly LeadLabelLegend _monthLegend;
    private List<Client> _monthClients = new();
    private List<Client> _statsClients = new();
    private List<SaleRecord> _monthSales = new();
    private List<SaleRecord> _salesWithoutDate = new();
    private Dictionary<int, string> _saleTypeNames = new();
    private int _salesWithDateCount;
    private bool _showSales;
    private int _dayChipLimit = CalendarDayChipLimit.Default;
    private bool _keepTabOnNextAppearing;
    private Dictionary<DateTime, int> _monthPoints = new();
    private readonly List<Label> _dayHeaderLabels = new();
    private int _leadTotal;
    private int _leadToday;
    private int _leadOneDay;
    private int _leadThreeDays;
    private int _leadFourToSixDays;
    private int _leadSevenDaysPlus;
    private int _monthLoadVersion;
    private bool _isOpeningDay;
    private DateTime _displayedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public CalendarPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _points = clientDb.Points;
        _sales = new SalesService(clientDb);
        _username = username;
        _monthLegend = new LeadLabelLegend(username, RenderMonthCells);
        _monthSelection = new LeadSelectionBar(RenderMonthCells,
            clients => BulkArchivePage.RunAsync(Navigation, _clientDb, clients),
            clients => BulkPostponePage.RunAsync(Navigation, _clientDb, clients), LoadMonthAsync,
            selectAllProvider: () => _monthClients.Where(c => LeadLabelFilter.Matches(c) &&
                c.ScheduledDate?.Month == _displayedMonth.Month &&
                c.ScheduledDate?.Year == _displayedMonth.Year),
            selectAllLabel: () => AppStrings.SelectMonth);

        Title = AppStrings.CalendarTitle;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _previousButton = new Button
        {
            FontSize = 24,
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            WidthRequest = 48
        };
        _previousButton.Clicked += async (_, _) => await ChangeMonthAsync(-1);

        _nextButton = new Button
        {
            FontSize = 24,
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.White,
            WidthRequest = 48
        };
        _nextButton.Clicked += async (_, _) => await ChangeMonthAsync(1);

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
        topBar.Add(_previousButton, 0, 0);
        topBar.Add(_monthLabel, 1, 0);
        topBar.Add(_nextButton, 2, 0);

        _calendarGrid = new Grid
        {
            ColumnSpacing = 4,
            RowSpacing = 4
        };
        for (int column = 0; column < 7; column++)
            _calendarGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        _calendarGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (int row = 0; row < 6; row++)
            _calendarGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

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
        _lblLead4to6d = new Label { FontSize = 12, TextColor = Color.FromArgb("#EF5350") };
        _lblLead7dPlus = new Label { FontSize = 12, TextColor = Color.FromArgb("#888888") };

        var statsStrip = new HorizontalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(0, 0, 0, 4),
            Children = { _lblLeadTotal, _lblLeadToday, _lblLead1d, _lblLead3d, _lblLead4to6d, _lblLead7dPlus }
        };
        _leadStatsScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = statsStrip
        };
        _leadsTab.Clicked += (_, _) => SwitchTab(false);
        _salesTab.Clicked += (_, _) => SwitchTab(true);
        _noDateSales.Clicked += async (_, _) =>
        {
            _keepTabOnNextAppearing = true;
            await DiagnosticNavigation.PushAsync(Navigation,
                new CalendarSalesDayPage(_clientDb, _username, null));
        };
        var tabBar = new FlexLayout
        {
            Direction = Microsoft.Maui.Layouts.FlexDirection.Row,
            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
            Children = { _leadsTab, _salesTab }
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
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            },
            Children =
            {
                tabBar,
                topBar,
                _leadStatsScroll,
                _noDateSales,
                _monthSelection,
                _monthLegend,
                calendarScroll
            }
        };
        Grid.SetRow(topBar, 1);
        Grid.SetRow(_leadStatsScroll, 2);
        Grid.SetRow(_noDateSales, 3);
        Grid.SetRow(_monthSelection, 4);
        Grid.SetRow(_monthLegend, 5);
        Grid.SetRow(calendarScroll, 6);
        UpdateTabs();
        ApplyLocalizedStrings();
    }

    private void RefreshLeadStats(IEnumerable<Client> clients)
    {
        int total = 0;
        int today = 0, d1 = 0, d3 = 0, d4to6 = 0, d7plus = 0;
        foreach (var c in clients)
        {
            total++;
            switch (ClientDatabaseService.GetLeadAging(c).Bucket)
            {
                case LeadAgingBucket.Today: today++; break;
                case LeadAgingBucket.OneDay: d1++; break;
                case LeadAgingBucket.TwoToThreeDays: d3++; break;
                case LeadAgingBucket.FourToSixDays: d4to6++; break;
                case LeadAgingBucket.SevenOrMoreDays: d7plus++; break;
            }
        }
        _leadTotal = total;
        _leadToday = today;
        _leadOneDay = d1;
        _leadThreeDays = d3;
        _leadFourToSixDays = d4to6;
        _leadSevenDaysPlus = d7plus;
        ApplyLeadStatsStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LeadSetupSettingsService.ReloadAsync();
        _dayChipLimit = LeadSetupSettingsService.Current.CalendarDayChipLimit;
        if (!_keepTabOnNextAppearing)
            _showSales = LeadSetupSettingsService.Current.CalendarDefaultTab ==
                CalendarDefaultTabs.SalesNotConnected;
        _keepTabOnNextAppearing = false;
        await LoadMonthAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadMonthAsync();
    }

    private async Task ChangeMonthAsync(int monthOffset)
    {
        _monthSelection.ClearSelection(false);
        _displayedMonth = _displayedMonth.AddMonths(monthOffset);
        await LoadMonthAsync();
    }

    private async Task LoadMonthAsync()
    {
        DiagnosticLog.Write("Calendar month reload started " + DiagnosticLog.StackState(Navigation));
        int loadVersion = ++_monthLoadVersion;
        ClearMonthCells();
        _monthPoints.Clear();

        await _clientDb.ExpireOverdueLeadsAsync(_username);
        var statsClients = await _clientDb.GetActiveClientsAsync(_username);
        DateTime monthToLoad = _displayedMonth;
        _monthLabel.Text = FormatMonth(monthToLoad);

        DateTime firstOfMonth = new(monthToLoad.Year, monthToLoad.Month, 1);
        DateTime firstVisibleDate = firstOfMonth.AddDays(-(int)firstOfMonth.DayOfWeek);
        DateTime lastVisibleDate = firstVisibleDate.AddDays(41);

        var allScheduledClients = await _clientDb.GetActiveScheduledClientsAsync(
            _username, firstVisibleDate, lastVisibleDate);
        var pointDays = await _points.GetDailyTotalsAsync(_clientDb, _username,
            firstVisibleDate, lastVisibleDate);
        var monthSales = await _sales.GetCalendarSalesAsync(_username,
            firstVisibleDate, lastVisibleDate);
        var noDateSales = await _sales.GetCalendarSalesWithoutDateAsync(_username);
        int salesWithDateCount = await _sales.GetCalendarSalesWithDateCountAsync(_username);
        var saleTypeNames = (await _sales.GetTypesAsync(_username))
            .ToDictionary(type => type.Id, type => type.Name);
        var clients = allScheduledClients;

        if (loadVersion != _monthLoadVersion)
        {
            DiagnosticLog.Write("Calendar month reload superseded " + DiagnosticLog.StackState(Navigation));
            return;
        }

        _monthClients = clients;
        _statsClients = statsClients;
        _monthPoints = pointDays.ToDictionary(day => day.Date, day => day.Points);
        _monthSales = monthSales;
        _salesWithoutDate = noDateSales;
        _salesWithDateCount = salesWithDateCount;
        _saleTypeNames = saleTypeNames;
        UpdateTabs();
        RenderMonthCells();
        await AutoArchiveReviewFlow.TryOpenAsync(this, _clientDb, _username);
        DiagnosticLog.Write("Calendar month reload finished " + DiagnosticLog.StackState(Navigation));
    }

    private void RenderMonthCells()
    {
        ClearMonthCells();
        DateTime monthToLoad = _displayedMonth;
        DateTime firstOfMonth = new(monthToLoad.Year, monthToLoad.Month, 1);
        DateTime firstVisibleDate = firstOfMonth.AddDays(-(int)firstOfMonth.DayOfWeek);
        _monthLegend.SetClients(_monthClients);
        var clients = _monthClients.Where(LeadLabelFilter.Matches).ToList();
        _monthSelection.SetCandidates(clients);
        RefreshLeadStats(_statsClients.Where(LeadLabelFilter.Matches));
        for (int index = 0; index < 42; index++)
        {
            DateTime date = firstVisibleDate.AddDays(index);
            var clientsForDate = clients
                .Where(c => c.ScheduledDate!.Value.Date == date.Date)
                .OrderBy(c => c.Name)
                .ToList();
            var salesForDate = _showSales ? _monthSales.Where(record =>
                record.Sale.FollowUpDate?.Date == date.Date).ToList() : [];
            var dayItems = _showSales
                ? salesForDate.Select(record => new CalendarDayItem(null, record)).ToList()
                : clientsForDate.Select(client => new CalendarDayItem(client, null)).ToList();
            var visible = CalendarChipCap.Apply(dayItems, _dayChipLimit);

            var dayHeader = new Grid { ColumnDefinitions =
                { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            dayHeader.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = date.Day.ToString(CultureInfo.InvariantCulture),
                TextColor = date.Month == monthToLoad.Month
                    ? Colors.White : Color.FromArgb("#555555"),
                FontSize = 12, HorizontalTextAlignment = TextAlignment.Start
            }), 0, 0);
            int dayPoints = _monthPoints.GetValueOrDefault(date.Date);
            if (!_showSales && date.Date <= DateTime.Today && dayPoints != 0)
            {
                var badge = new Frame
                {
                    Style = (Style)Application.Current!.Resources["CalendarPointsBadgeFrameStyle"],
                    Content = new Label
                    {
                        Style = (Style)Application.Current.Resources["CalendarPointsBadgeTextStyle"],
                        Text = AppStrings.CalendarPointsBadge(dayPoints)
                    }
                };
                dayHeader.Add(badge, 1, 0);
            }
            var cellContent = new VerticalStackLayout { Spacing = 3, Children = { dayHeader } };

            Button? selectDay = null;
            if (!_showSales && clientsForDate.Count > 0)
            {
                selectDay = new Button { Text = AppStrings.SelectDay, FontSize = 9,
                    HeightRequest = 24, Padding = new Thickness(3, 0),
                    BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
                selectDay.Clicked += (_, _) => _monthSelection.SelectClients(clientsForDate);
                cellContent.Children.Add(selectDay);
            }
            var chips = new List<Frame>();
            foreach (var client in visible.Visible.Where(item => item.Lead != null)
                .Select(item => item.Lead!))
            {
                var style = MustCallVisuals.Resolve(client, Color.FromArgb("#1565C0"), Colors.White);
                bool selected = _monthSelection.IsSelected(client);
                var chipText = new Label
                {
                    Text = $"{AppLayout.FixedText($"{client.ClosingChance}%")} - {client.Title}",
                    BackgroundColor = selected || style.BorderWidth > 0 ? style.Fill : Colors.Transparent,
                    TextColor = style.Font,
                    FontSize = 11,
                    LineBreakMode = LineBreakMode.TailTruncation
                };
                var chip = new Frame
                {
                    BackgroundColor = selected ? Color.FromArgb("#42A5F5") : style.BorderWidth > 0
                        ? MustCallVisuals.HighlightBackground : style.Fill,
                    CornerRadius = 4,
                    Padding = new Thickness(selected || style.BorderWidth > 0 ? 4 : 2),
                    HasShadow = false,
                    Content = selected && style.BorderWidth > 0
                        ? new Frame { BackgroundColor = MustCallVisuals.HighlightBackground,
                            Padding = new Thickness(4), HasShadow = false, Content = chipText }
                        : chipText
                };
                var chipTap = new TapGestureRecognizer();
                chipTap.Tapped += async (_, _) =>
                {
                    if (_monthSelection.HasSelection) _monthSelection.ToggleCandidate(client);
                    else await OpenDayAsync(date);
                };
                chip.GestureRecognizers.Add(chipTap);
                chips.Add(chip);
                cellContent.Children.Add(chip);
            }
            foreach (var record in visible.Visible.Where(item => item.Sale != null)
                .Select(item => item.Sale!))
            {
                var saleChip = new Frame
                {
                    Style = (Style)Application.Current!.Resources["CalendarSalesChipStyle"],
                    Content = new Label
                    {
                        Style = (Style)Application.Current.Resources["CalendarSalesChipTextStyle"],
                        Text = AppStrings.CalendarSaleChip(record.Sale.Name,
                            record.TypeIds.Where(_saleTypeNames.ContainsKey)
                                .Select(id => _saleTypeNames[id]))
                    }
                };
                saleChip.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () => await OpenDayAsync(date))
                });
                chips.Add(saleChip);
                cellContent.Children.Add(saleChip);
            }
            if (visible.HiddenCount > 0)
            {
                var moreChip = new Frame
                {
                    Style = (Style)Application.Current!.Resources["CalendarMoreChipStyle"],
                    Content = new Label
                    {
                        Style = (Style)Application.Current.Resources["CalendarMoreChipTextStyle"],
                        Text = AppStrings.CalendarMoreChips(visible.HiddenCount)
                    }
                };
                var moreTap = new TapGestureRecognizer();
                moreTap.Tapped += async (_, _) => await OpenDayAsync(date);
                moreChip.GestureRecognizers.Add(moreTap);
                chips.Add(moreChip);
                cellContent.Children.Add(moreChip);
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
                MinimumHeightRequest = Math.Max(85, 54 +
                    (Math.Clamp(_dayChipLimit, CalendarDayChipLimit.Minimum,
                        CalendarDayChipLimit.Maximum) + 1) * 21),
                VerticalOptions = LayoutOptions.Fill,
                Content = cellContent
            };
            var cellTap = new TapGestureRecognizer();
            cellTap.Tapped += async (_, args) =>
            {
                if (IsInside(args, selectDay) || chips.Any(chip => IsInside(args, chip)))
                    return;
                var originalColor = dayCell.BackgroundColor;
                dayCell.BackgroundColor = Color.FromArgb("#34345A");
                await Task.Delay(70);
                dayCell.BackgroundColor = originalColor;
                await OpenDayAsync(date);
            };
            dayCell.GestureRecognizers.Add(cellTap);
            SetDayCellPointerCursor(dayCell);

            int row = index / 7 + 1;
            int column = index % 7;
            _calendarGrid.Add(dayCell, column, row);
        }
    }

    private void ClearMonthCells()
    {
        while (_calendarGrid.Children.Count > _dayHeaderLabels.Count)
            _calendarGrid.Children.RemoveAt(_calendarGrid.Children.Count - 1);
    }

    private ContentPage BuildClientsForDatePage(DateTime date, string username,
        ClientDatabaseService clientDb)
        => new ClientsForDatePage(date, username, clientDb);

    private async Task OpenDayAsync(DateTime date)
    {
        if (_isOpeningDay) return;
        _isOpeningDay = true;
        try
        {
            _keepTabOnNextAppearing = true;
            await DiagnosticNavigation.PushAsync(Navigation,
                _showSales ? new CalendarSalesDayPage(_clientDb, _username, date)
                    : BuildClientsForDatePage(date, _username, _clientDb));
        }
        finally
        {
            _isOpeningDay = false;
        }
    }

    private static bool IsInside(TappedEventArgs args, View? view)
    {
        if (view == null) return false;
        Point? position = args.GetPosition(view);
        return position is { } point && point.X >= 0 && point.Y >= 0 &&
            point.X < view.Width && point.Y < view.Height;
    }

    private static void SetDayCellPointerCursor(Frame dayCell)
    {
#if WINDOWS
        dayCell.HandlerChanged += (_, _) =>
        {
            if (dayCell.Handler?.PlatformView is not Microsoft.UI.Xaml.FrameworkElement nativeView)
                return;
            void ApplyCursor() =>
                typeof(Microsoft.UI.Xaml.UIElement).InvokeMember("ProtectedCursor",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.SetProperty,
                    null, nativeView,
                    [Microsoft.UI.Input.InputSystemCursor.Create(
                        Microsoft.UI.Input.InputSystemCursorShape.Hand)]);
            if (nativeView.IsLoaded) ApplyCursor();
            else nativeView.Loaded += (_, _) => ApplyCursor();
        };
#endif
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.CalendarTitle;
        _monthSelection.ApplyLocalizedStrings();
        RenderMonthCells();
        _previousButton.Text = AppLayout.PreviousSymbol;
        _nextButton.Text = AppLayout.NextSymbol;
        var headers = AppStrings.DayHeaders;
        for (int index = 0; index < _dayHeaderLabels.Count; index++)
            _dayHeaderLabels[index].Text = headers[index];

        _monthLabel.Text = FormatMonth(_displayedMonth);
        UpdateTabs();
        ApplyLeadStatsStrings();
    }

    private void SwitchTab(bool sales)
    {
        if (_showSales == sales) return;
        _showSales = sales;
        _monthSelection.ClearSelection(false);
        UpdateTabs();
        RenderMonthCells();
    }

    private void UpdateTabs()
    {
        _leadsTab.Text = AppStrings.CalendarLeadsTab;
        _salesTab.Text = AppStrings.CalendarSalesTab(_salesWithDateCount);
        _leadsTab.BackgroundColor = (Color)Application.Current!.Resources[
            _showSales ? "PointBreakdownPanel" : "PointBreakdownCard"];
        _salesTab.BackgroundColor = (Color)Application.Current.Resources[
            _showSales ? "PointBreakdownCard" : "PointBreakdownPanel"];
        _noDateSales.Text = AppStrings.CalendarNoFollowUpDate(_salesWithoutDate.Count);
        _noDateSales.IsVisible = _showSales;
        _leadStatsScroll.IsVisible = !_showSales;
        _monthSelection.IsVisible = !_showSales;
        _monthLegend.IsVisible = !_showSales;
    }

    private static string FormatMonth(DateTime month)
    {
        var culture = AppStrings.Language == AppLanguage.English
            ? CultureInfo.GetCultureInfo("en-US")
            : CultureInfo.GetCultureInfo("he-IL");
        return $"{month.ToString("MMMM", culture)} {AppLayout.FixedText(month.Year)}";
    }

    private void ApplyLeadStatsStrings()
    {
        _lblLeadTotal.Text = AppStrings.LeadTotal(_leadTotal);
        _lblLeadToday.Text = AppStrings.LeadToday(_leadToday);
        _lblLead1d.Text = AppStrings.LeadOneDay(_leadOneDay);
        _lblLead3d.Text = AppStrings.LeadTwoToThreeDays(_leadThreeDays);
        _lblLead4to6d.Text = AppStrings.LeadFourToSixDays(_leadFourToSixDays);
        _lblLead7dPlus.Text = AppStrings.LeadSevenDaysPlus(_leadSevenDaysPlus);
    }

    private sealed class ClientsForDatePage : LocalizedContentPage
    {
        private readonly DateTime _date;
        private readonly string _username;
        private readonly ClientDatabaseService _clientDb;
        private readonly PointsService _points;
        private readonly PointsBreakdownView _pointsBreakdown;
        private readonly VerticalStackLayout _list;
        private readonly LeadBoard _board;
        private readonly LeadBoardViewControls _viewControls;
        private readonly LeadSelectionBar _selectionBar;
        private readonly LeadLabelLegend _legend;
        private readonly Label _emptyLabel;
        private readonly SemaphoreSlim _reloadLock = new(1, 1);
        private List<Client> _clients = new();
        private List<ClientCategory> _categories = new();
        private bool _isActionRunning;
        private bool _isClosing;

        public ClientsForDatePage(
            DateTime date,
            string username,
            ClientDatabaseService clientDb)
        {
            _date = date.Date;
            _username = username;
            _clientDb = clientDb;
            _points = clientDb.Points;
            _pointsBreakdown = new PointsBreakdownView(true, expanded: false,
                compactUnearned: true)
            { IsVisible = _date <= DateTime.Today };
            _legend = new LeadLabelLegend(username, RenderClients);
            _list = new VerticalStackLayout { Spacing = 10 };
            _selectionBar = new LeadSelectionBar(
                RenderClients,
                selected => BulkArchivePage.RunAsync(Navigation, _clientDb, selected),
                selected => BulkPostponePage.RunAsync(Navigation, _clientDb, selected),
                () => ReloadClientsAsync(runExpiryCheck: false, closeIfEmpty: true));
            _viewControls = new LeadBoardViewControls(
                "calendar_day",
                [
                    LeadBoardGroupingMode.ClosingChance,
                    LeadBoardGroupingMode.LastCalled,
                    LeadBoardGroupingMode.Category
                ]);
            _viewControls.Changed += RenderClients;
            _board = new LeadBoard(horizontalOnly: true) { IsVisible = false };
            _emptyLabel = new Label
            {
                Text = AppStrings.NoLeadsOnCalendarDay,
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                IsVisible = false
            };
            Title = AppLayout.FixedText(
                date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            BackgroundColor = Color.FromArgb("#1A1A2E");
            Content = new ScrollView
            {
                Orientation = ScrollOrientation.Vertical,
                Content = new VerticalStackLayout
                {
                    Padding = new Thickness(16),
                    Spacing = 10,
                    Children =
                    {
                        _pointsBreakdown,
                        _selectionBar,
                        _viewControls,
                        _legend,
                        _emptyLabel,
                        _list,
                        _board
                    }
                }
            };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_isActionRunning || _selectionBar.IsActionRunning || _isClosing)
            {
                DiagnosticLog.Write($"Skipped Calendar day OnAppearing reload page={DiagnosticLog.PageName(this)} actionRunning={_isActionRunning || _selectionBar.IsActionRunning}");
                return;
            }
            if (!await WaitForAppearingNavigationAsync()) return;
            await ReloadClientsAsync(runExpiryCheck: true);
            await AutoArchiveReviewFlow.TryOpenAsync(this, _clientDb, _username);
        }

        internal override async Task RefreshAfterSyncAsync()
        {
            await base.RefreshAfterSyncAsync();
            await ReloadClientsAsync(runExpiryCheck: false);
        }

        private async Task ReloadClientsAsync(
            bool runExpiryCheck,
            bool closeIfEmpty = false)
        {
            DiagnosticLog.Write($"Calendar day reload started closeIfEmpty={closeIfEmpty} " +
                DiagnosticLog.StackState(Navigation));
            await _reloadLock.WaitAsync();
            try
            {
                if (_isClosing) return;
                _selectionBar.ClearSelection(renderCards: false);
                if (runExpiryCheck)
                {
                    await _clientDb.ExpireOverdueLeadsAsync(_username);
                }

                _clients = (await _clientDb.GetActiveScheduledClientsAsync(
                    _username, _date, _date))
                    .OrderBy(client => client.Name)
                    .ToList();
                _categories = await _clientDb.GetCategoriesAsync(_username);
                await LoadPointsAsync();
                if (DiagnosticNavigation.IsNavigating)
                    DiagnosticLog.Write($"Deferred Calendar day render page={DiagnosticLog.PageName(this)}");
                await DiagnosticNavigation.RunAfterNavigationAsync(() => Task.CompletedTask);
                DiagnosticLog.Write($"Calendar day render running page={DiagnosticLog.PageName(this)}");
                RenderClients();

                if (closeIfEmpty && _clients.Count == 0 && !_isClosing)
                {
                    if (DiagnosticNavigation.IsNavigating)
                        DiagnosticLog.Write($"Deferred Calendar day close page={DiagnosticLog.PageName(this)}");
                    await DiagnosticNavigation.RunAfterNavigationAsync(() => Task.CompletedTask);
                    if (Navigation.NavigationStack.LastOrDefault() == this)
                    {
                        _isClosing = true;
                        await DiagnosticNavigation.PopAsync(Navigation);
                    }
                }
            }
            finally
            {
                _reloadLock.Release();
                DiagnosticLog.Write("Calendar day reload finished " + DiagnosticLog.StackState(Navigation));
            }
        }

        private async Task LoadPointsAsync()
        {
            _pointsBreakdown.IsVisible = _date <= DateTime.Today;
            if (_pointsBreakdown.IsVisible)
                await _pointsBreakdown.LoadAsync(_clientDb, _points, _username, _date);
        }

        private void RenderClients()
        {
            _legend.SetClients(_clients);
            var visible = _clients.Where(LeadLabelFilter.Matches).ToList();
            _selectionBar.SetCandidates(visible);
            bool boardView = _viewControls.ViewMode == LeadListViewMode.Board;
            bool empty = visible.Count == 0;
            _emptyLabel.Text = _clients.Count > 0 && empty
                ? AppStrings.NoLeadsMatchLabel : AppStrings.NoLeadsOnCalendarDay;
            _emptyLabel.IsVisible = empty;
            _list.IsVisible = !empty && !boardView;
            _board.IsVisible = !empty && boardView;
            if (empty) return;
            if (boardView)
            {
                _board.Render(
                    visible,
                    _categories,
                    _viewControls.GroupingMode,
                    CreateBoardCard);
                return;
            }

            _list.Children.Clear();
            foreach (var client in visible)
                _list.Children.Add(CreateClientCard(client));
        }

        private View CreateBoardCard(Client client)
        {
            var archiveButton = CreateCardActionButton(AppStrings.Archive);
            archiveButton.Clicked += async (_, _) =>
                await RunSingleActionAsync(() =>
                    ArchiveFlow.RunAsync(this, _clientDb, client));
            var postponeButton = CreateCardActionButton(AppStrings.Postpone);
            postponeButton.Clicked += async (_, _) =>
                await RunSingleActionAsync(() =>
                    PostponeFlow.RunAsync(this, _clientDb, client));

            var card = new LeadBoardCard(
                client,
                [archiveButton, postponeButton], () => ReloadClientsAsync(false),
                editAction: () => new LeadFormFlow(this, _clientDb, _username,
                    () => ReloadClientsAsync(false)).ShowAsync(client));
            _selectionBar.ConfigureCard(card, client);
            return card;
        }

        private View CreateClientCard(Client client)
        {
            var content = new VerticalStackLayout { Spacing = 5 };
            content.Children.Add(new Label
            {
                Text = $"{AppLayout.FixedText($"{client.ClosingChance}%")} - {client.Title}",
                TextColor = Colors.White,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold
            });
            content.Children.Add(new Label
            {
                Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
                TextColor = Colors.White
            });
            content.Children.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = LeadPhoneDisplay.Format(client.PhoneNumber, AppStrings.PrivacyMode),
                TextColor = Color.FromArgb("#90CAF9")
            }));
            content.Children.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = client.ClientNumber,
                TextColor = Color.FromArgb("#CCCCCC")
            }));
            content.Children.Add(new Label
            {
                Text = client.Notes,
                TextColor = Color.FromArgb("#CCCCCC")
            });
            content.Children.Add(new AutoArchiveNote(client));
            content.Children.Add(new MustCallControl(client, () => ReloadClientsAsync(false)));
            content.Children.Add(new LeadLabelControl(client, () => ReloadClientsAsync(false)));
            content.Children.Add(new LeadCardAgeInfo(client));

            var archiveButton = CreateCardActionButton(AppStrings.Archive);
            archiveButton.Clicked += async (_, _) =>
                await RunSingleActionAsync(() =>
                    ArchiveFlow.RunAsync(this, _clientDb, client));
            var postponeButton = CreateCardActionButton(AppStrings.Postpone);
            postponeButton.Clicked += async (_, _) =>
                await RunSingleActionAsync(() =>
                    PostponeFlow.RunAsync(this, _clientDb, client));
            content.Children.Add(new HorizontalStackLayout
            {
                Spacing = 8,
                HorizontalOptions = LayoutOptions.End,
                Children = { archiveButton, postponeButton }
            });

            var card = new Frame
            {
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(12),
                HasShadow = false,
                Content = content
            };
            _selectionBar.ConfigureCard(card, client);
            return card;
        }

        private async Task RunSingleActionAsync(Func<Task<bool>> action)
        {
            if (_isActionRunning || _isClosing) return;
            _isActionRunning = true;
            DiagnosticLog.Write("Calendar day action started " + DiagnosticLog.StackState(Navigation));
            try
            {
                if (!await action()) return;
                DiagnosticLog.Write("Calendar day caller reload started " + DiagnosticLog.StackState(Navigation));
                await ReloadClientsAsync(runExpiryCheck: false, closeIfEmpty: true);
                DiagnosticLog.Write("Calendar day caller reload finished " + DiagnosticLog.StackState(Navigation));
            }
            finally
            {
                _isActionRunning = false;
                DiagnosticLog.Write("Calendar day action finished " + DiagnosticLog.StackState(Navigation));
            }
        }

        private static Button CreateCardActionButton(string text) => new()
        {
            Text = text,
            FontSize = 11,
            HeightRequest = 28,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Color.FromArgb("#AAAAAA"),
            CornerRadius = 6
        };

        protected override void ApplyLocalizedStrings()
        {
            _emptyLabel.Text = AppStrings.NoLeadsOnCalendarDay;
            _pointsBreakdown.ApplyLocalizedStrings();
            _selectionBar.ApplyLocalizedStrings();
            _viewControls.ApplyLocalizedStrings();
            RenderClients();
        }

        protected override Task RefreshPrivacyContentAsync() =>
            ReloadClientsAsync(runExpiryCheck: false);
    }
}
