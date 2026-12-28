using System.Globalization;
using Microsoft.Maui.Layouts;
using Specter.Services;

namespace Specter.Views;

public sealed class CallsPage : LocalizedContentPage
{
    private enum Period { Week, Month, ThirtyDays, AllTime }

    private readonly CallsService _calls;
    private readonly PointsService _points;
    private readonly string _username;
    private readonly Label _count = new() { TextColor = Colors.White, FontSize = 48,
        FontAttributes = FontAttributes.Bold };
    private readonly Label _countCaption = new() { TextColor = Colors.White, FontSize = 14 };
    private readonly Label _dayLabel = new() { TextColor = Colors.White, FontSize = 16,
        VerticalTextAlignment = TextAlignment.Center };
    private readonly Label _dayHeading = Heading();
    private readonly Label _trendHeading = Heading();
    private readonly Label _periodHeading = Heading();
    private readonly Label _attributionNote = new() { TextColor = Color.FromArgb("#AAAAAA"), FontSize = 11 };
    private readonly Button _previous = SmallButton();
    private readonly Button _next = SmallButton();
    private readonly Button _today = SmallButton();
    private readonly FlexLayout _periodTabs = new() { Direction = FlexDirection.Row,
        Wrap = FlexWrap.Wrap, AlignItems = FlexAlignItems.Center };
    private readonly VerticalStackLayout _dayRows = new() { Spacing = 4 };
    private readonly VerticalStackLayout _trendRows = new() { Spacing = 3 };
    private readonly VerticalStackLayout _periodRows = new() { Spacing = 5 };
    private CallsSnapshot? _snapshot;
    private DateTime _selectedDay = DateTime.Today;
    private Period _period = Period.Month;
    private bool _subscribed;

    public CallsPage(ClientDatabaseService database, PointsService points, string username)
    {
        _calls = new CallsService(database);
        _points = points;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _previous.Clicked += (_, _) => { _selectedDay = _selectedDay.AddDays(-1); Render(); };
        _next.Clicked += (_, _) => { _selectedDay = _selectedDay.AddDays(1); Render(); };
        _today.Clicked += (_, _) => { _selectedDay = DateTime.Today; Render(); };
        var dayNav = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center, Children = { _previous, _dayLabel, _next, _today } };
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(16), Spacing = 10,
            Children =
            {
                new HorizontalStackLayout { Spacing = 16, Children =
                {
                    new VerticalStackLayout { Spacing = 0, Children = { _count, _countCaption } },
                    dayNav
                } },
                _dayHeading, _dayRows, _trendHeading, _trendRows,
                _periodHeading, _periodTabs, _attributionNote, _periodRows
            }
        } };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        if (!_subscribed) { _points.PointsChanged += HandlePointsChanged; _subscribed = true; }
        await ReloadAsync();
    }

    protected override void OnDisappearing()
    {
        if (_subscribed) { _points.PointsChanged -= HandlePointsChanged; _subscribed = false; }
        base.OnDisappearing();
    }

    private async void HandlePointsChanged(string username)
    {
        if (username == _username) await ReloadAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _snapshot = await _calls.GetAsync(_username);
        Render();
    }

    private void Render()
    {
        if (_snapshot == null) return;
        int dayCount = _snapshot.DayCount(_selectedDay);
        _count.Text = AppLayout.FixedText(dayCount);
        _countCaption.Text = AppStrings.CallsSelectedDay(_selectedDay == DateTime.Today);
        _dayLabel.Text = AppLayout.FixedText(_selectedDay.ToString("dd/MM/yyyy"));
        _dayRows.Children.Clear();
        foreach (var row in _snapshot.DayCategories(_selectedDay))
            _dayRows.Children.Add(new Label { Text = AppStrings.CallsDayCategory(row.Name,
                row.Calls, dayCount == 0 ? 0 : (int)Math.Round(100d * row.Calls / dayCount)),
                TextColor = Colors.White, FontSize = 13 });
        if (dayCount == 0) _dayRows.Children.Add(EmptyLabel(AppStrings.CallsNoDayCalls));

        _trendRows.Children.Clear();
        for (int offset = 0; offset < 14; offset++)
        {
            DateTime day = DateTime.Today.AddDays(-offset);
            var button = SmallButton();
            button.Text = AppStrings.CallsTrendDay(day, _snapshot.DayCount(day));
            button.BackgroundColor = Color.FromArgb(day == _selectedDay ? "#1565C0" : "#2A2A3E");
            button.HorizontalOptions = LayoutOptions.Fill;
            button.Clicked += (_, _) => { _selectedDay = day; Render(); };
            _trendRows.Children.Add(button);
        }

        _periodTabs.Children.Clear();
        foreach (Period period in Enum.GetValues<Period>())
        {
            var button = SmallButton();
            button.Text = PeriodName(period);
            button.Margin = new Thickness(2);
            button.BackgroundColor = Color.FromArgb(period == _period ? "#1565C0" : "#424242");
            button.Clicked += (_, _) => { _period = period; Render(); };
            _periodTabs.Children.Add(button);
        }
        DateTime today = DateTime.Today;
        DateTime? start = _period switch
        {
            Period.Week => today.AddDays(-((7 + (int)today.DayOfWeek -
                (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek) % 7)),
            Period.Month => new DateTime(today.Year, today.Month, 1),
            Period.ThirtyDays => today.AddDays(-29),
            _ => null
        };
        _periodRows.Children.Clear();
        var categories = _snapshot.PeriodCategories(start, _period == Period.AllTime ? null : today.AddDays(1));
        foreach (var row in categories)
        {
            int decided = row.Sold + row.NotSold;
            string closing = row.ClosingPercentage is double rate
                ? AppStrings.CallsPercent(rate) : AppStrings.CallsNoRate;
            string perHundred = row.Calls == 0 ? AppStrings.CallsNoRate :
                AppStrings.CallsDecimal(100d * row.Sold / row.Calls);
            _periodRows.Children.Add(new Frame { BackgroundColor = Color.FromArgb("#2A2A3E"),
                BorderColor = Color.FromArgb("#424242"), CornerRadius = 6,
                Padding = new Thickness(9, 6), HasShadow = false,
                Content = new VerticalStackLayout { Spacing = 2, Children =
                {
                    new Label { Text = row.Name, TextColor = Colors.White,
                        FontAttributes = FontAttributes.Bold, FontSize = 13 },
                    new Label { Text = AppStrings.CallsPeriodMetrics(row.Calls, row.Sold,
                        closing, decided, perHundred), TextColor = Color.FromArgb("#CCCCCC"),
                        FontSize = 11, LineBreakMode = LineBreakMode.WordWrap }
                } } });
        }
        if (categories.Count == 0) _periodRows.Children.Add(EmptyLabel(AppStrings.CallsNoPeriodData));
    }

    private static string PeriodName(Period period) => period switch
    {
        Period.Week => AppStrings.CallsThisWeek,
        Period.Month => AppStrings.CallsThisMonth,
        Period.ThirtyDays => AppStrings.CallsLastThirtyDays,
        _ => AppStrings.CallsAllTime
    };

    private static Label Heading() => new() { TextColor = Color.FromArgb("#90CAF9"),
        FontAttributes = FontAttributes.Bold, FontSize = 16 };
    private static Label EmptyLabel(string text) => new() { Text = text,
        TextColor = Color.FromArgb("#AAAAAA"), FontSize = 12 };
    private static Button SmallButton() => new() { BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White, FontSize = 11, HeightRequest = 30,
        Padding = new Thickness(8, 0), CornerRadius = 5 };

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.CallsTitle;
        _previous.Text = AppStrings.CallsPreviousDay;
        _next.Text = AppStrings.CallsNextDay;
        _today.Text = AppStrings.Today;
        _dayHeading.Text = AppStrings.CallsDayBreakdown;
        _trendHeading.Text = AppStrings.CallsRecentDays;
        _periodHeading.Text = AppStrings.CallsCategoryBreakdown;
        _attributionNote.Text = AppStrings.CallsAttributionNote;
        Render();
    }
}
