using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class StatsPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly VerticalStackLayout _contentLayout;
    private readonly Picker _rangePicker = new()
    {
        Style = (Style)Application.Current!.Resources["StatsRangePickerStyle"]
    };
    private readonly DatePicker _startDate = new()
    {
        Style = (Style)Application.Current!.Resources["StatsRangeDatePickerStyle"], Date = DateTime.Today
    };
    private readonly DatePicker _endDate = new()
    {
        Style = (Style)Application.Current!.Resources["StatsRangeDatePickerStyle"], Date = DateTime.Today
    };
    private readonly Label _rangeTitle = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
        FontAttributes = FontAttributes.Bold
    };
    private readonly Label _startTitle = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"]
    };
    private readonly Label _endTitle = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"]
    };
    private readonly VerticalStackLayout _customDates = new() { Spacing = 5, IsVisible = false };
    private readonly Frame _rangePanel;
    private static readonly StatsRangePreset[] RangeOrder =
    [
        StatsRangePreset.ThisMonth, StatsRangePreset.LastMonth, StatsRangePreset.Last30Days,
        StatsRangePreset.Last90Days, StatsRangePreset.ThisYear, StatsRangePreset.AllTime,
        StatsRangePreset.Custom
    ];
    private StatsRangePreset _rangePreset = StatsRangePreset.AllTime;
    private bool _settingRange;
    private List<Client>? _clients;
    private List<SaleRecord> _sales = new();
    private Dictionary<int, string> _conductNames = new();
    private PointsSalesAlignment? _alignment;

    public StatsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _contentLayout = new VerticalStackLayout
        {
            Padding = new Thickness(20),
            Spacing = 16
        };

        _customDates.Children.Add(_startTitle);
        _customDates.Children.Add(_startDate);
        _customDates.Children.Add(_endTitle);
        _customDates.Children.Add(_endDate);
        _rangePanel = new Frame
        {
            Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
            Margin = new Thickness(20, 20, 20, 0),
            Content = new VerticalStackLayout { Spacing = 7,
                Children = { _rangeTitle, _rangePicker, _customDates } }
        };
        _rangePicker.SelectedIndexChanged += (_, _) =>
        {
            if (_settingRange || _rangePicker.SelectedIndex < 0) return;
            _rangePreset = RangeOrder[_rangePicker.SelectedIndex];
            _customDates.IsVisible = _rangePreset == StatsRangePreset.Custom;
            if (_clients != null) RenderStats(_clients);
        };
        _startDate.DateSelected += (_, _) =>
        {
            if (!_settingRange && _rangePreset == StatsRangePreset.Custom && _clients != null)
                RenderStats(_clients);
        };
        _endDate.DateSelected += (_, _) =>
        {
            if (!_settingRange && _rangePreset == StatsRangePreset.Custom && _clients != null)
                RenderStats(_clients);
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout { Spacing = 0,
                Children = { _rangePanel, _contentLayout } }
        };
        Title = AppStrings.StatsTitle;
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        _settingRange = true;
        _rangePreset = StatsRangePreset.AllTime;
        _rangePicker.SelectedIndex = Array.IndexOf(RangeOrder, _rangePreset);
        _startDate.Date = DateTime.Today;
        _endDate.Date = DateTime.Today;
        _customDates.IsVisible = false;
        _settingRange = false;
        _clients = await _clientDb.GetArchivedClientsAsync(_username);
        await LoadSaleConductsAsync();
        _alignment = await new PointsSalesAlignmentService(_clientDb, _username).GetAsync();
        RenderStats(_clients);
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        _clients = await _clientDb.GetArchivedClientsAsync(_username);
        await LoadSaleConductsAsync();
        _alignment = await new PointsSalesAlignmentService(_clientDb, _username).GetAsync();
        RenderStats(_clients);
    }

    private async Task LoadSaleConductsAsync()
    {
        var sales = new SalesService(_clientDb);
        _sales = await sales.GetMonthAsync(_username, null);
        _conductNames = (await sales.GetConductsAsync(_username)).ToDictionary(x => x.Id, x => x.Name);
    }

    private void RenderStats(List<Client> clients)
    {
        Title = AppStrings.StatsTitle;
        _contentLayout.Children.Clear();
        _rangePanel.FlowDirection = AppLayout.CurrentFlowDirection;
        var selection = StatsDateRanges.Select(_rangePreset, DateTime.Today,
            _startDate.Date, _endDate.Date);
        var allClients = clients;
        clients = selection.Current.Filter(allClients);

        int total = clients.Count;
        var decidedClients = clients.Where(ArchivePredictionStats.IsDecided).ToList();
        var prediction = ArchivePredictionStats.Summarize(clients);
        int sold = prediction.Sold;
        int truePositives = prediction.TruePositives;
        int falsePositives = prediction.FalsePositives;
        int trueNegatives = prediction.TrueNegatives;
        int falseNegatives = prediction.FalseNegatives;
        int correctPredictions = prediction.Correct;

        _contentLayout.Children.Add(CreateSectionTitle(
            AppStrings.OverallStats));

        var overallGrid = CreateStatsGrid();
        AddStatRow(overallGrid, AppStrings.TotalArchivedLeads, total.ToString());
        string closeRate = _rangePreset == StatsRangePreset.AllTime
            ? Percent(sold, decidedClients.Count)
            : prediction.CloseRate is double close ? AppStrings.StatsPercentValue(close) : AppStrings.StatsNoData;
        string accuracy = _rangePreset == StatsRangePreset.AllTime
            ? Percent(correctPredictions, decidedClients.Count)
            : prediction.AccuracyRate is double rate ? AppStrings.StatsPercentValue(rate) : AppStrings.StatsNoData;
        AddStatRow(overallGrid, AppStrings.TotalSold, $"{sold} ({closeRate})");
        if (_rangePreset != StatsRangePreset.AllTime)
        {
            AddStatRow(overallGrid, AppStrings.StatsDecidedOutcomes,
                AppLayout.FixedText(prediction.Decided));
            AddStatRow(overallGrid, AppStrings.StatsCloseRate, closeRate);
        }
        AddStatRow(overallGrid, AppStrings.Accuracy, accuracy);
        AddStatRow(overallGrid, AppStrings.TruePositives, truePositives.ToString());
        AddStatRow(overallGrid, AppStrings.FalsePositives, falsePositives.ToString());
        AddStatRow(overallGrid, AppStrings.TrueNegatives, trueNegatives.ToString());
        AddStatRow(overallGrid, AppStrings.FalseNegatives, falseNegatives.ToString());
        _contentLayout.Children.Add(overallGrid);
        if (selection.Previous != null)
        {
            var previous = ArchivePredictionStats.Summarize(
                selection.Previous.Filter(allClients));
            if (ArchivePredictionStats.CanCompare(prediction, previous))
                _contentLayout.Children.Add(CreateComparisonCard(prediction, previous));
        }

        if (_alignment != null)
            _contentLayout.Children.Add(CreatePointsSalesSection(_alignment));

        var monthlyGroups = clients
            .Where(client => client.ArchivedAt.HasValue)
            .GroupBy(client => new
            {
                client.ArchivedAt!.Value.Year,
                client.ArchivedAt.Value.Month
            })
            .OrderByDescending(group => group.Key.Year)
            .ThenByDescending(group => group.Key.Month)
            .ToList();

        if (monthlyGroups.Count > 0)
        {
            _contentLayout.Children.Add(CreateSectionTitle(
                AppStrings.MonthlyBreakdown));

            foreach (var monthGroup in monthlyGroups)
            {
                var monthClients = monthGroup.Where(ArchivePredictionStats.IsDecided).ToList();
                int monthSold = monthClients.Count(ArchivePredictionStats.IsSold);
                int monthNotSold = monthClients.Count - monthSold;
                var monthDate = new DateTime(
                    monthGroup.Key.Year,
                    monthGroup.Key.Month,
                    1);
                var monthCulture = AppStrings.Language == AppLanguage.English
                    ? System.Globalization.CultureInfo.GetCultureInfo("en-US")
                    : System.Globalization.CultureInfo.GetCultureInfo("he-IL");
                string monthName = $"{monthDate.ToString("MMMM", monthCulture)} " +
                    AppLayout.FixedText(monthDate.Year);

                _contentLayout.Children.Add(new Label
                {
                    Text = monthName,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#90CAF9")
                });

                var monthGrid = CreateStatsGrid();
                AddStatRow(monthGrid, AppStrings.Sold, monthSold.ToString());
                AddStatRow(monthGrid, AppStrings.NotSold, monthNotSold.ToString());
                _contentLayout.Children.Add(monthGrid);

                var conducts = StatsDateRanges.ConductCountsForMonth(monthDate, monthGroup, _sales)
                    .Where(item => _conductNames.ContainsKey(item.Key))
                    .Select(item => new { Name = _conductNames[item.Key], Count = item.Value })
                    .OrderByDescending(item => item.Count)
                    .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (conducts.Count > 0)
                {
                    _contentLayout.Children.Add(new Label
                    {
                        Text = AppStrings.SaleConductsLabel,
                        FontSize = 14,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb("#4CAF50"),
                        Margin = new Thickness(0, 4, 0, 0)
                    });
                    foreach (var conduct in conducts)
                    {
                        _contentLayout.Children.Add(new Label
                        {
                            Text = $"{conduct.Name}: {conduct.Count}",
                            FontSize = 13,
                            TextColor = Colors.White,
                            Margin = new Thickness(12, 0)
                        });
                    }
                }
            }
        }

        _contentLayout.Children.Add(CreateSectionTitle(
            AppStrings.PerRangeBreakdown));

        var rangeGrid = CreateStatsGrid();
        var ranges = new (int Minimum, int Maximum)[]
        {
            (0, 9),
            (10, 19),
            (20, 29),
            (30, 39),
            (40, 49),
            (50, 59),
            (60, 69),
            (70, 79),
            (80, 89),
            (90, 100)
        };

        foreach (var range in ranges)
        {
            var clientsInRange = decidedClients.Where(client =>
                client.ClosingChance >= range.Minimum &&
                client.ClosingChance <= range.Maximum).ToList();
            if (clientsInRange.Count == 0) continue;

            int rangeSold = clientsInRange.Count(ArchivePredictionStats.IsSold);
            int rangeCorrect = clientsInRange.Count(client =>
                ArchivePredictionStats.IsPredictedSale(client) == ArchivePredictionStats.IsSold(client));
            string rangeLabel = AppLayout.FixedText(
                $"{range.Minimum}–{range.Maximum}%");
            string rangeValue = AppStrings.RangeStats(
                clientsInRange.Count,
                rangeSold,
                Percent(rangeSold, clientsInRange.Count),
                Percent(rangeCorrect, clientsInRange.Count));
            AddStatRow(rangeGrid, rangeLabel, rangeValue);
        }

        _contentLayout.Children.Add(rangeGrid);
    }

    private static Grid CreateStatsGrid() => new()
    {
        ColumnSpacing = 16,
        RowSpacing = 10,
        ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Star)
        }
    };

    private static Frame CreatePointsSalesSection(PointsSalesAlignment alignment)
    {
        var section = new VerticalStackLayout { Spacing = 10 };
        section.Children.Add(new Label
        {
            Text = AppStrings.PointsSalesTitle,
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold,
            FontSize = 20
        });
        section.Children.Add(new Label
        {
            Text = AppStrings.PointsSalesRangeNote,
            Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"]
        });
        foreach (var window in alignment.Windows)
        {
            var content = new VerticalStackLayout { Spacing = 9 };
            content.Children.Add(new Label
            {
                Text = window.Days == 30 ? AppStrings.StatsLast30Days : AppStrings.StatsLast90Days,
                Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
                FontAttributes = FontAttributes.Bold,
                FontSize = 16
            });
            AddAlignmentMetric(content, AppStrings.PointsSalesTotalPoints,
                AppLayout.FixedText(window.TotalPoints));
            AddAlignmentMetric(content, AppStrings.PointsSalesSalesMade,
                AppLayout.FixedText(window.SalesMade));
            AddAlignmentMetric(content, AppStrings.PointsSalesPointsPerSale,
                window.PointsPerSale is decimal perSale
                    ? AppLayout.FixedText(perSale.ToString("0.##"))
                    : AppStrings.PointsSalesNoSales);
            AddAlignmentMetric(content, AppStrings.PointsSalesCorrelation,
                AppLayout.FixedText(AppStrings.PointsSalesCorrelationValue(
                    window.Correlation, window.CorrelationBand)));
            AddAlignmentMetric(content, AppStrings.PointsSalesWorkingDays,
                AppLayout.FixedText(window.WorkingDays));

            foreach (var rule in window.Rules)
            {
                var ruleContent = new VerticalStackLayout { Spacing = 5 };
                ruleContent.Children.Add(new Label
                {
                    Text = string.IsNullOrWhiteSpace(rule.Purpose)
                        ? AppStrings.PointsSalesUnknownRule : rule.Purpose,
                    Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
                    FontAttributes = FontAttributes.Bold
                });
                AddAlignmentMetric(ruleContent, AppStrings.PointsSalesRulePoints,
                    AppLayout.FixedText(rule.Points));
                AddAlignmentMetric(ruleContent, AppStrings.PointsSalesShare,
                    rule.SharePercent is decimal share
                        ? AppLayout.FixedText($"{share:0.#}%") : AppStrings.StatsNoData);
                AddAlignmentMetric(ruleContent, AppStrings.PointsSalesCorrelation,
                    AppLayout.FixedText(AppStrings.PointsSalesCorrelationValue(
                        rule.Correlation, rule.CorrelationBand)));
                AddAlignmentMetric(ruleContent, AppStrings.PointsSalesPointDays,
                    AppLayout.FixedText(rule.PointDays));
                if (rule.Status != PointsSalesAlignmentStatus.None)
                    ruleContent.Children.Add(new Label
                    {
                        Text = rule.Status == PointsSalesAlignmentStatus.Review
                            ? AppStrings.PointsSalesReview : AppStrings.PointsSalesNotEnoughData,
                        Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"],
                        FontAttributes = FontAttributes.Bold
                    });
                content.Children.Add(new Frame
                {
                    Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
                    Content = ruleContent
                });
            }
            section.Children.Add(new Frame
            {
                Style = (Style)Application.Current!.Resources["PointBreakdownCardStyle"],
                Content = content
            });
        }
        return new Frame
        {
            Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
            FlowDirection = AppLayout.CurrentFlowDirection,
            Content = section
        };
    }

    private static void AddAlignmentMetric(VerticalStackLayout parent, string title, string value)
    {
        var row = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        row.Add(new Label
        {
            Text = title,
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"]
        }, 0, 0);
        row.Add(new Label
        {
            Text = value,
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.End
        }, 1, 0);
        parent.Children.Add(row);
    }

    private static Frame CreateComparisonCard(ArchivePredictionSummary current,
        ArchivePredictionSummary previous)
    {
        var rows = new VerticalStackLayout { Spacing = 6 };
        rows.Children.Add(new Label { Text = AppStrings.StatsPreviousPeriod,
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold });
        AddComparisonRow(rows, AppStrings.StatsCloseRate,
            AppStrings.StatsPercentValue(current.CloseRate!.Value),
            AppStrings.StatsPercentValue(previous.CloseRate!.Value),
            AppStrings.StatsPercentChange(current.CloseRate.Value - previous.CloseRate.Value));
        AddComparisonRow(rows, AppStrings.Accuracy,
            AppStrings.StatsPercentValue(current.AccuracyRate!.Value),
            AppStrings.StatsPercentValue(previous.AccuracyRate!.Value),
            AppStrings.StatsPercentChange(current.AccuracyRate.Value - previous.AccuracyRate.Value));
        AddCountComparison(rows, AppStrings.StatsDecidedOutcomes, current.Decided, previous.Decided);
        AddCountComparison(rows, AppStrings.Sold, current.Sold, previous.Sold);
        AddCountComparison(rows, AppStrings.StatsDecidedNotSold, current.NotSold, previous.NotSold);
        AddCountComparison(rows, AppStrings.TruePositives, current.TruePositives, previous.TruePositives);
        AddCountComparison(rows, AppStrings.FalsePositives, current.FalsePositives, previous.FalsePositives);
        AddCountComparison(rows, AppStrings.TrueNegatives, current.TrueNegatives, previous.TrueNegatives);
        AddCountComparison(rows, AppStrings.FalseNegatives, current.FalseNegatives, previous.FalseNegatives);
        return new Frame { Style = (Style)Application.Current.Resources["PointBreakdownPanelStyle"],
            FlowDirection = AppLayout.CurrentFlowDirection, Content = rows };
    }

    private static void AddCountComparison(VerticalStackLayout rows, string title,
        int current, int previous) => AddComparisonRow(rows, title,
            AppLayout.FixedText(current), AppLayout.FixedText(previous),
            AppStrings.StatsCountChange(current - previous));

    private static void AddComparisonRow(VerticalStackLayout rows, string title,
        string current, string previous, string change)
    {
        var heading = new Grid { ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)
        } };
        heading.Add(new Label { Text = title,
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"] }, 0, 0);
        heading.Add(new Label { Text = current,
            Style = (Style)Application.Current.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold }, 1, 0);
        rows.Children.Add(new Frame { Style = (Style)Application.Current.Resources["PointBreakdownCardStyle"],
            Content = new VerticalStackLayout { Spacing = 2, Children =
            {
                heading,
                new Label { Text = AppStrings.StatsPreviousChange(previous, change),
                    Style = (Style)Application.Current.Resources["PointBreakdownMutedStyle"] }
            } } });
    }

    private static Label CreateSectionTitle(string text) => new()
    {
        Text = text,
        FontSize = 20,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#1565C0")
    };

    private static void AddStatRow(Grid grid, string label, string value)
    {
        int row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.Add(new Label
        {
            Text = label,
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        }, 0, row);
        grid.Add(new Label
        {
            Text = value,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.End,
            VerticalTextAlignment = TextAlignment.Center
        }, 1, row);
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.StatsTitle;
        _settingRange = true;
        _rangeTitle.Text = AppStrings.StatsDateRange;
        _startTitle.Text = AppStrings.StatsStartDate;
        _endTitle.Text = AppStrings.StatsEndDate;
        _rangePicker.Items.Clear();
        foreach (string name in new[] { AppStrings.StatsThisMonth, AppStrings.StatsLastMonth,
            AppStrings.StatsLast30Days, AppStrings.StatsLast90Days, AppStrings.StatsThisYear,
            AppStrings.StatsAllTime, AppStrings.StatsCustom })
            _rangePicker.Items.Add(name);
        _rangePicker.SelectedIndex = Array.IndexOf(RangeOrder, _rangePreset);
        _settingRange = false;
        if (_clients != null)
            RenderStats(_clients);
    }

    private static string Percent(int count, int total) =>
        AppLayout.FixedText(
            total == 0 ? "0%" : $"{count * 100.0 / total:0.#}%");
}
