using System.Globalization;
using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class PointsPage : LocalizedContentPage
{
    private enum ChartRange { ThirtyDays, NinetyDays, TwelveMonths }

    private readonly ClientDatabaseService _clientDb;
    private readonly PointsService _points;
    private readonly string _username;
    private readonly Label _chartHeading;
    private readonly Button _thirtyDaysButton;
    private readonly Button _ninetyDaysButton;
    private readonly Button _twelveMonthsButton;
    private readonly PointsChart _chart;
    private readonly Label _monthlyHeading;
    private readonly VerticalStackLayout _monthlyTable;
    private readonly Label _scoringHeading;
    private readonly Button _addRuleButton;
    private readonly Label _discussionHelp;
    private readonly Button _copyDiscussionButton;
    private readonly Button _pasteDiscussionButton;
    private readonly VerticalStackLayout _ruleList;
    private readonly PointsBreakdownView _breakdownView;
    private readonly Picker _ruleSetPicker;
    private readonly Button _ruleSetThirtyButton;
    private readonly Button _ruleSetNinetyButton;
    private readonly Button _ruleSetAllButton;
    private readonly Label _ruleSetHeading;
    private readonly Label _ruleSetChooseLabel;
    private readonly Label _ruleSetHistoryHeading;
    private readonly VerticalStackLayout _ruleSetChart;
    private readonly VerticalStackLayout _ruleSetHistory;
    private readonly VerticalStackLayout _ruleSetAverages;
    private readonly Label _pairHeading;
    private readonly Label _pairALabel;
    private readonly Label _pairBLabel;
    private readonly Picker _pairAPicker;
    private readonly Picker _pairBPicker;
    private readonly VerticalStackLayout _pairDetails;
    private readonly Button _dailyToggle;
    private readonly Label _dailyExplanation;
    private readonly VerticalStackLayout _dailyContent;
    private readonly HashSet<int> _expandedHistorySets = [];
    private IReadOnlyList<RewardRuleSet> _ruleSets = [];
    private RuleSetComparison? _ruleSetComparison;
    private RuleSetComparison? _pairAComparison;
    private RuleSetComparison? _pairBComparison;
    private string _ruleSetPeriod = RuleSetPeriods.Last30Days;
    private int _selectedRuleSetId;
    private int _pairAId;
    private int _pairBId;
    private int _pairLoadVersion;
    private bool _settingRuleSetPicker;
    private bool _settingPairPickers;
    private bool _dailyExpanded;
    private ChartRange _range = ChartRange.ThirtyDays;
    private IReadOnlyList<DailyPointTotal> _chartData = [];
    private IReadOnlyList<MonthlyPointAverage> _monthlyAverages = [];
    private IReadOnlyList<RewardRule> _rules = [];
    private IReadOnlyList<RewardStatOption> _statOptions = [];
    private readonly List<Button> _ruleActionButtons = [];
    private bool _isListening;
    private bool _isActionRunning;

    public PointsPage(
        ClientDatabaseService clientDb,
        PointsService points,
        string username)
    {
        _clientDb = clientDb;
        _points = points;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _chartHeading = CreateHeading();
        _thirtyDaysButton = CreateRangeButton();
        _ninetyDaysButton = CreateRangeButton();
        _twelveMonthsButton = CreateRangeButton();
        _thirtyDaysButton.Clicked += async (_, _) => await ChangeRangeAsync(ChartRange.ThirtyDays);
        _ninetyDaysButton.Clicked += async (_, _) => await ChangeRangeAsync(ChartRange.NinetyDays);
        _twelveMonthsButton.Clicked += async (_, _) => await ChangeRangeAsync(ChartRange.TwelveMonths);
        _chart = new PointsChart(240);
        _monthlyHeading = CreateHeading();
        _monthlyTable = new VerticalStackLayout { Spacing = 4 };
        _scoringHeading = CreateHeading();
        _addRuleButton = CreatePrimaryButton();
        _addRuleButton.Clicked += async (_, _) => await EditRuleAsync(null);
        _discussionHelp = new Label { TextColor = Color.FromArgb("#D7D7E8"), LineBreakMode = LineBreakMode.WordWrap };
        _copyDiscussionButton = CreateSecondaryButton("");
        _pasteDiscussionButton = CreateSecondaryButton("");
        _copyDiscussionButton.Clicked += async (_, _) => await CopyDiscussionAsync();
        _pasteDiscussionButton.Clicked += async (_, _) => await PasteDiscussionAsync();
        _ruleList = new VerticalStackLayout { Spacing = 10 };
        _breakdownView = new PointsBreakdownView(collapsible: false);
        _ruleSetHeading = new Label { Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold, FontSize = 20 };
        _ruleSetChooseLabel = new Label { Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"] };
        _ruleSetHistoryHeading = new Label { Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold, FontSize = 16 };
        _ruleSetPicker = new Picker { Style = (Style)Application.Current!.Resources["StatsRangePickerStyle"] };
        _ruleSetThirtyButton = new Button { Style = (Style)Application.Current!.Resources["PointBreakdownToggleStyle"] };
        _ruleSetNinetyButton = new Button { Style = (Style)Application.Current!.Resources["PointBreakdownToggleStyle"] };
        _ruleSetAllButton = new Button { Style = (Style)Application.Current!.Resources["PointBreakdownToggleStyle"] };
        _ruleSetThirtyButton.Clicked += async (_, _) => await ChangeRuleSetPeriodAsync(RuleSetPeriods.Last30Days);
        _ruleSetNinetyButton.Clicked += async (_, _) => await ChangeRuleSetPeriodAsync(RuleSetPeriods.Last90Days);
        _ruleSetAllButton.Clicked += async (_, _) => await ChangeRuleSetPeriodAsync(RuleSetPeriods.AllTime);
        _ruleSetPicker.SelectedIndexChanged += async (_, _) =>
        {
            if (_settingRuleSetPicker || _ruleSetPicker.SelectedIndex < 0 ||
                _ruleSetPicker.SelectedIndex >= _ruleSets.Count) return;
            _selectedRuleSetId = _ruleSets[_ruleSetPicker.SelectedIndex].Id;
            await LoadRuleSetComparisonAsync();
        };
        _ruleSetChart = new VerticalStackLayout { Spacing = 6 };
        _ruleSetHistory = new VerticalStackLayout { Spacing = 6 };
        _ruleSetAverages = new VerticalStackLayout { Spacing = 5 };
        _pairHeading = new Label { Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold, FontSize = 16 };
        _pairALabel = new Label { Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"] };
        _pairBLabel = new Label { Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"] };
        _pairAPicker = new Picker { Style = (Style)Application.Current!.Resources["StatsRangePickerStyle"] };
        _pairBPicker = new Picker { Style = (Style)Application.Current!.Resources["StatsRangePickerStyle"] };
        _pairDetails = new VerticalStackLayout { Spacing = 6 };
        _pairAPicker.SelectedIndexChanged += async (_, _) => await ChangePairSetAsync(true);
        _pairBPicker.SelectedIndexChanged += async (_, _) => await ChangePairSetAsync(false);
        _dailyToggle = new Button { Style = (Style)Application.Current!.Resources["PointBreakdownToggleStyle"] };
        _dailyToggle.Clicked += (_, _) =>
        {
            _dailyExpanded = !_dailyExpanded;
            UpdateDailyVisibility();
        };
        _dailyExplanation = new Label { Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] };
        _dailyContent = new VerticalStackLayout { Spacing = 6, IsVisible = false,
            Children = { _dailyExplanation, _ruleSetChart } };
        var pairPickers = new Grid { ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star) } };
        pairPickers.Add(new VerticalStackLayout { Spacing = 3,
            Children = { _pairALabel, _pairAPicker } }, 0, 0);
        pairPickers.Add(new VerticalStackLayout { Spacing = 3,
            Children = { _pairBLabel, _pairBPicker } }, 1, 0);
        var ruleSetPanel = new Frame
        {
            Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
            Content = new VerticalStackLayout { Spacing = 9, Children =
            {
                _ruleSetHeading, _ruleSetChooseLabel, _ruleSetPicker,
                new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
                    Children = { _ruleSetThirtyButton, _ruleSetNinetyButton, _ruleSetAllButton } },
                _ruleSetAverages, _ruleSetHistoryHeading, _ruleSetHistory,
                new Frame { Style = (Style)Application.Current!.Resources["PointBreakdownCardStyle"],
                    Content = new VerticalStackLayout { Spacing = 7, Children =
                    { _pairHeading, pairPickers, _pairDetails } } },
                _dailyToggle, _dailyContent
            } }
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Spacing = 14,
                Children =
                {
                    _chartHeading,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            _thirtyDaysButton,
                            _ninetyDaysButton,
                            _twelveMonthsButton
                        }
                    },
                    _chart,
                    ruleSetPanel,
                    _monthlyHeading,
                    new ScrollView
                    {
                        Orientation = ScrollOrientation.Horizontal,
                        Content = _monthlyTable
                    },
                    _scoringHeading,
                    _discussionHelp,
                    new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
                        Children = { _copyDiscussionButton, _pasteDiscussionButton } },
                    _addRuleButton,
                    _ruleList,
                    _breakdownView
                }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        _selectedRuleSetId = 0;
        _ruleSetPeriod = RuleSetPeriods.Last30Days;
        _pairAId = 0;
        _pairBId = 0;
        _dailyExpanded = false;
        _expandedHistorySets.Clear();
        UpdateDailyVisibility();
        if (!_isListening)
        {
            _points.PointsChanged += HandlePointsChanged;
            _isListening = true;
        }
        await LoadAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    protected override void OnDisappearing()
    {
        if (_isListening)
        {
            _points.PointsChanged -= HandlePointsChanged;
            _isListening = false;
        }
        base.OnDisappearing();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.PointsTitle;
        _chartHeading.Text = AppStrings.PointHistory;
        _thirtyDaysButton.Text = AppStrings.PointRangeThirtyDays;
        _ninetyDaysButton.Text = AppStrings.PointRangeNinetyDays;
        _twelveMonthsButton.Text = AppStrings.PointRangeTwelveMonths;
        _monthlyHeading.Text = AppStrings.MonthlyPointAverages;
        _scoringHeading.Text = AppStrings.RewardRules;
        _discussionHelp.Text = AppStrings.RewardDiscussionHelp;
        _copyDiscussionButton.Text = AppStrings.RewardDiscussionCopy;
        _pasteDiscussionButton.Text = AppStrings.RewardDiscussionPaste;
        _addRuleButton.Text = AppStrings.RewardAddRule;
        _breakdownView.ApplyLocalizedStrings();
        _ruleSetHeading.Text = AppStrings.RuleSetCompareTitle;
        _ruleSetChooseLabel.Text = AppStrings.RuleSetChoose;
        _ruleSetThirtyButton.Text = AppStrings.PointRangeThirtyDays;
        _ruleSetNinetyButton.Text = AppStrings.PointRangeNinetyDays;
        _ruleSetAllButton.Text = AppStrings.RuleSetAllTime;
        _ruleSetHistoryHeading.Text = AppStrings.RuleSetHistoryTitle;
        _pairHeading.Text = AppStrings.RuleSetCompareTwo;
        _pairALabel.Text = AppStrings.RuleSetSetA;
        _pairBLabel.Text = AppStrings.RuleSetSetB;
        _dailyExplanation.Text = AppStrings.RuleSetPartialExplanation;
        UpdateRuleSetButtons();
        RenderRuleSetPicker();
        RenderPairPickers();
        RenderRuleSetComparison();
        RenderPairDetails();
        UpdateRangeButtons();
        RenderMonthlyTable();
        RenderRules();
    }

    private async Task LoadAsync()
    {
        await LoadChartAsync();
        _monthlyAverages = await _points.GetMonthlyAveragesAsync(_clientDb, _username);
        _statOptions = await _points.GetStatOptionsAsync(_clientDb, _username);
        _rules = await _points.GetRulesAsync(_clientDb, _username);
        _ruleSets = await new RewardRuleSetService(_clientDb, _username).GetSetsAsync();
        if (_selectedRuleSetId == 0 || _ruleSets.All(item => item.Id != _selectedRuleSetId))
            _selectedRuleSetId = _ruleSets.Last().Id;
        if (_pairAId == 0 || _ruleSets.All(item => item.Id != _pairAId))
            _pairAId = _ruleSets.Count > 1 ? _ruleSets[^2].Id : _ruleSets[^1].Id;
        if (_pairBId == 0 || _ruleSets.All(item => item.Id != _pairBId))
            _pairBId = _ruleSets[^1].Id;
        RenderRuleSetPicker();
        RenderPairPickers();
        await LoadRuleSetComparisonAsync();
        await LoadPairComparisonAsync();
        await _breakdownView.LoadAsync(_clientDb, _points, _username, DateTime.Today);
        RenderMonthlyTable();
        RenderRules();
    }

    private void RenderRuleSetPicker()
    {
        if (_ruleSetPicker == null) return;
        _settingRuleSetPicker = true;
        _ruleSetPicker.Items.Clear();
        foreach (var set in _ruleSets)
            _ruleSetPicker.Items.Add(AppStrings.RuleSetSetNumber(set.Number));
        _ruleSetPicker.SelectedIndex = _ruleSets.ToList().FindIndex(item => item.Id == _selectedRuleSetId);
        _settingRuleSetPicker = false;
    }

    private void RenderPairPickers()
    {
        _settingPairPickers = true;
        bool available = _ruleSets.Count > 1;
        _pairALabel.IsVisible = _pairAPicker.IsVisible = available;
        _pairBLabel.IsVisible = _pairBPicker.IsVisible = available;
        _pairAPicker.Items.Clear();
        _pairBPicker.Items.Clear();
        foreach (var set in _ruleSets)
        {
            string title = AppStrings.RuleSetSetNumber(set.Number);
            _pairAPicker.Items.Add(title);
            _pairBPicker.Items.Add(title);
        }
        _pairAPicker.SelectedIndex = _ruleSets.ToList().FindIndex(set => set.Id == _pairAId);
        _pairBPicker.SelectedIndex = _ruleSets.ToList().FindIndex(set => set.Id == _pairBId);
        _settingPairPickers = false;
    }

    private async Task ChangePairSetAsync(bool first)
    {
        if (_settingPairPickers) return;
        int index = first ? _pairAPicker.SelectedIndex : _pairBPicker.SelectedIndex;
        if (index < 0 || index >= _ruleSets.Count) return;
        if (first) _pairAId = _ruleSets[index].Id;
        else _pairBId = _ruleSets[index].Id;
        await LoadPairComparisonAsync();
    }

    private async Task LoadPairComparisonAsync()
    {
        int version = ++_pairLoadVersion;
        if (_ruleSets.Count < 2)
        {
            _pairAComparison = _pairBComparison = null;
            RenderPairDetails();
            return;
        }
        int aId = _pairAId, bId = _pairBId;
        string period = _ruleSetPeriod;
        var service = new RewardRuleSetService(_clientDb, _username);
        var first = await service.CompareAsync(aId, period);
        var second = aId == bId ? first : await service.CompareAsync(bId, period);
        if (version != _pairLoadVersion || aId != _pairAId || bId != _pairBId ||
            period != _ruleSetPeriod) return;
        _pairAComparison = first;
        _pairBComparison = second;
        RenderPairDetails();
    }

    private void RenderPairDetails()
    {
        _pairDetails.Children.Clear();
        if (_ruleSets.Count < 2)
        {
            _pairDetails.Children.Add(new Label { Text = AppStrings.RuleSetCompareUnavailable,
                Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] });
            return;
        }
        if (_pairAComparison == null || _pairBComparison == null ||
            _pairAComparison.Set.Id != _pairAId || _pairBComparison.Set.Id != _pairBId ||
            _pairAComparison.Period != _ruleSetPeriod || _pairBComparison.Period != _ruleSetPeriod)
            return;
        var totals = new Grid { ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star) } };
        totals.Add(CreatePairTotal(_pairAComparison), 0, 0);
        totals.Add(CreatePairTotal(_pairBComparison), 1, 0);
        _pairDetails.Children.Add(totals);
        var differences = RewardRuleSetPresentation.Differences(
            _pairAComparison.Set, _pairBComparison.Set);
        if (differences.Count == 0)
            _pairDetails.Children.Add(new Label { Text = AppStrings.RuleSetNoDifferences,
                Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] });
        else
            foreach (var difference in differences)
                _pairDetails.Children.Add(new Label { Text = FormatRuleSetDifference(difference),
                    Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"] });
    }

    private Frame CreatePairTotal(RuleSetComparison comparison)
    {
        int known = comparison.Days.Sum(day => day.RescoredPoints ?? 0);
        string value = comparison.Days.Any(day => !day.RescoredPoints.HasValue)
            ? AppStrings.RuleSetKnownSubtotal(known) : AppLayout.FixedText(known);
        return new Frame { Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
            Content = new VerticalStackLayout { Spacing = 3, Children =
            {
                new Label { Text = AppStrings.RuleSetSetNumber(comparison.Set.Number),
                    Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
                    FontAttributes = FontAttributes.Bold },
                new Label { Text = AppStrings.RuleSetTotalPoints,
                    Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] },
                new Label { Text = value,
                    Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
                    FontAttributes = FontAttributes.Bold }
            } } };
    }

    private void UpdateDailyVisibility()
    {
        _dailyContent.IsVisible = _dailyExpanded;
        _dailyToggle.Text = AppStrings.RuleSetDailyToggle(
            _ruleSetComparison?.Days.Count ?? 0, _dailyExpanded);
    }

    private async Task ChangeRuleSetPeriodAsync(string period)
    {
        if (_ruleSetPeriod == period) return;
        _ruleSetPeriod = period;
        UpdateRuleSetButtons();
        await LoadRuleSetComparisonAsync();
        await LoadPairComparisonAsync();
    }

    private void UpdateRuleSetButtons()
    {
        Color selected = (Color)Application.Current!.Resources["RuleSetSelectedButton"];
        Color normal = (Color)Application.Current!.Resources["PointBreakdownPanel"];
        _ruleSetThirtyButton.BackgroundColor = _ruleSetPeriod == RuleSetPeriods.Last30Days ? selected : normal;
        _ruleSetNinetyButton.BackgroundColor = _ruleSetPeriod == RuleSetPeriods.Last90Days ? selected : normal;
        _ruleSetAllButton.BackgroundColor = _ruleSetPeriod == RuleSetPeriods.AllTime ? selected : normal;
    }

    private async Task LoadRuleSetComparisonAsync()
    {
        if (_selectedRuleSetId == 0) return;
        _ruleSetComparison = await new RewardRuleSetService(_clientDb, _username)
            .CompareAsync(_selectedRuleSetId, _ruleSetPeriod);
        RenderRuleSetComparison();
    }

    private void RenderRuleSetComparison()
    {
        if (_ruleSetChart == null) return;
        _ruleSetChart.Children.Clear();
        _ruleSetAverages.Children.Clear();
        _ruleSetHistory.Children.Clear();
        if (_ruleSetComparison != null)
        {
            string Average(decimal? value) => value.HasValue
                ? AppLayout.FixedText(value.Value.ToString("0.##", CultureInfo.InvariantCulture))
                : AppStrings.RuleSetNoAverage;
            AddRuleSetValue(_ruleSetAverages, AppStrings.RuleSetFirstAverage,
                Average(_ruleSetComparison.FirstAverage));
            AddRuleSetValue(_ruleSetAverages, AppStrings.RuleSetSecondAverage,
                Average(_ruleSetComparison.SecondAverage));
            AddRuleSetValue(_ruleSetAverages, AppStrings.RuleSetAverageChange,
                Average(_ruleSetComparison.Change));
            var days = _ruleSetComparison.Days;
            bool weekly = _ruleSetPeriod != RuleSetPeriods.Last30Days;
            var groups = days.Select((day, index) => (day, index))
                .GroupBy(item => weekly ? item.index / 7 : item.index)
                .Select(group => new
                {
                    First = group.First().day.Date,
                    Last = group.Last().day.Date,
                    Actual = group.Sum(item => item.day.ActualPoints),
                    Rescored = group.All(item => item.day.RescoredPoints.HasValue)
                        ? (int?)group.Sum(item => item.day.RescoredPoints!.Value) : null,
                    PartialIds = group.SelectMany(item => item.day.PartialRuleIds).Distinct().ToList()
                }).ToList();
            int maximum = groups.SelectMany(item => new[] { item.Actual, item.Rescored ?? 0 })
                .DefaultIfEmpty(0).Max();
            maximum = Math.Max(1, maximum);
            foreach (var group in groups)
            {
                string date = group.First.ToString("d", CultureInfo.CurrentCulture);
                if (group.First != group.Last)
                    date += "–" + group.Last.ToString("d", CultureInfo.CurrentCulture);
                var item = new VerticalStackLayout { Spacing = 4 };
                item.Children.Add(new Label { Text = AppLayout.FixedText(date),
                    Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
                    FontAttributes = FontAttributes.Bold });
                var actual = new VerticalStackLayout { Spacing = 3 };
                actual.Children.Add(new Label { Text = AppStrings.RuleSetActual(group.Actual),
                    Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] });
                actual.Children.Add(new ProgressBar { Progress = Math.Clamp((double)group.Actual / maximum, 0, 1),
                    Style = (Style)Application.Current!.Resources["RuleSetActualBarStyle"] });
                var rescored = new VerticalStackLayout { Spacing = 3 };
                if (group.Rescored.HasValue)
                {
                    rescored.Children.Add(new Label { Text = AppStrings.RuleSetRescored(group.Rescored.Value),
                        Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] });
                    rescored.Children.Add(new ProgressBar { Progress = Math.Clamp((double)group.Rescored.Value / maximum, 0, 1),
                        Style = (Style)Application.Current!.Resources["RuleSetRescoredBarStyle"] });
                }
                else
                {
                    string names = string.Join(", ", group.PartialIds.Select(id =>
                        _ruleSetComparison.Set.Rules.FirstOrDefault(rule => rule.Id == id) is RewardRule rule
                            ? RewardRuleSetPresentation.RuleName(rule, RuleSetStatName)
                            : AppStrings.RuleSetUnavailableRule).Distinct());
                    rescored.Children.Add(new Label { Text = AppStrings.RuleSetPartialRules(names),
                        Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] });
                }
                var bars = new Grid { ColumnSpacing = 8,
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Star) } };
                bars.Add(actual, 0, 0);
                bars.Add(rescored, 1, 0);
                item.Children.Add(bars);
                _ruleSetChart.Children.Add(new Frame { Style = (Style)Application.Current!.Resources["PointBreakdownCardStyle"],
                    Content = item });
            }
        }
        for (int index = 0; index < _ruleSets.Count; index++)
        {
            var set = _ruleSets[index];
            RewardRuleSet? previous = index > 0 ? _ruleSets[index - 1] : null;
            RewardRuleSet? next = index + 1 < _ruleSets.Count ? _ruleSets[index + 1] : null;
            string from = DateTime.TryParseExact(set.ActiveFromLocalDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var startDate)
                ? startDate.ToString("d", CultureInfo.CurrentCulture) : set.ActiveFromLocalDate;
            string until = next == null ? AppStrings.RuleSetPresent
                : DateTime.TryParseExact(next.ActiveFromLocalDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var nextDate)
                    ? (nextDate > startDate ? nextDate.AddDays(-1) : nextDate)
                        .ToString("d", CultureInfo.CurrentCulture)
                    : next.ActiveFromLocalDate;
            var differences = RewardRuleSetPresentation.Differences(previous, set);
            int added = differences.Count(change => change.Kind == RuleSetChangeKind.Added);
            int removed = differences.Count(change => change.Kind == RuleSetChangeKind.Removed);
            int reweighted = differences.Count(change => change.Kind == RuleSetChangeKind.Reweighted);
            int changed = differences.Count(change => change.Kind == RuleSetChangeKind.Changed);
            var card = new VerticalStackLayout { Spacing = 3 };
            card.Children.Add(new Label { Text = AppStrings.RuleSetSummary(set.Number, from, until, set.Rules.Count),
                Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
                FontAttributes = FontAttributes.Bold });
            card.Children.Add(new Label { Text = previous == null ? AppStrings.RuleSetNoPrevious
                    : AppStrings.RuleSetChangeSummary(added, removed, reweighted, changed),
                Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] });
            if (_expandedHistorySets.Contains(set.Id))
                foreach (var difference in differences)
                    card.Children.Add(new Label { Text = FormatRuleSetDifference(difference),
                        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"] });
            var frame = new Frame { Style = (Style)Application.Current!.Resources["PointBreakdownCardStyle"],
                Content = card };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (!_expandedHistorySets.Add(set.Id)) _expandedHistorySets.Remove(set.Id);
                RenderRuleSetComparison();
            };
            frame.GestureRecognizers.Add(tap);
            _ruleSetHistory.Children.Add(frame);
        }
        UpdateDailyVisibility();
    }

    private static void AddRuleSetValue(VerticalStackLayout target, string title, string value)
    {
        target.Children.Add(new Label { Text = title + ": " + value,
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"] });
    }

    private string RuleSetStatName(string code)
    {
        var option = _statOptions.FirstOrDefault(item => item.Code == code);
        if (option != null) return option.Name;
        if (RewardStatCodes.TryGetSaleTypeId(code, out _))
            return AppStrings.RuleSetUnavailableSaleType;
        if (RewardStatCodes.TryGetChecklistNumberId(code, out _))
            return AppStrings.RuleSetUnavailableChecklistNumber;
        if (RewardStatCodes.TryGetChecklistItemId(code, out _))
            return AppStrings.RuleSetUnavailableChecklistItem;
        return RewardStatCodes.Available.Contains(code)
            ? AppStrings.RewardStatName(code) : AppStrings.RuleSetUnavailableStat;
    }

    private string RuleSetRuleName(RewardRule rule) =>
        RewardRuleSetPresentation.RuleName(rule, RuleSetStatName);

    private string RuleSetRuleValue(RewardRule rule)
    {
        string details = AppStrings.RewardRuleDetails(rule.RuleType,
            RuleSetStatName(rule.StatCode), RuleSetStatName(rule.DenominatorStatCode),
            rule.RuleType == RewardRuleTypes.DailyGoal ? rule.TargetPercentage : rule.Percentage,
            rule.PointsPerPercentagePoint, rule.MinimumPercentage, rule.FlatBonus,
            rule.TargetCount, rule.GoalPoints, rule.PointsPerUnit, rule.MaximumPercentage);
        string trigger = rule.TriggerCode == RewardTriggerCodes.Live
            ? AppStrings.RewardLive
            : $"{AppStrings.RewardOnChecklist}: " +
                (rule.ChecklistSection == ShiftChecklistSections.Start
                    ? AppStrings.StartOfShift : AppStrings.EndOfShift);
        return AppStrings.RuleSetRuleWithOrder(
            AppStrings.RewardRuleWithStatus(details, trigger, rule.IsEnabled),
            rule.SortOrder + 1);
    }

    private string FormatRuleSetDifference(RuleSetChange change)
    {
        if (change.Kind == RuleSetChangeKind.Added)
            return AppStrings.RuleSetAddedLine(RuleSetRuleName(change.After!),
                RuleSetRuleValue(change.After!));
        if (change.Kind == RuleSetChangeKind.Removed)
            return AppStrings.RuleSetRemovedLine(RuleSetRuleName(change.Before!),
                RuleSetRuleValue(change.Before!));
        if (change.Kind == RuleSetChangeKind.Reweighted)
            return AppStrings.RuleSetReweightedLine(RuleSetRuleName(change.After!),
                RuleSetRuleValue(change.Before!), RuleSetRuleValue(change.After!));
        return AppStrings.RuleSetChangedLine(
            AppStrings.RuleSetRuleDescriptor(RuleSetRuleName(change.Before!),
                RuleSetRuleValue(change.Before!)),
            AppStrings.RuleSetRuleDescriptor(RuleSetRuleName(change.After!),
                RuleSetRuleValue(change.After!)));
    }

    private async Task LoadChartAsync()
    {
        DateTime today = DateTime.Today;
        _chartData = _range switch
        {
            ChartRange.ThirtyDays => await _points.GetDailyTotalsAsync(
                _clientDb, _username, today.AddDays(-29), today),
            ChartRange.NinetyDays => await _points.GetDailyTotalsAsync(
                _clientDb, _username, today.AddDays(-89), today),
            _ => await _points.GetLastTwelveMonthlyTotalsAsync(
                _clientDb, _username, today)
        };
        _chart.SetData(
            _chartData,
            _range == ChartRange.TwelveMonths,
            today);
    }

    private async Task ChangeRangeAsync(ChartRange range)
    {
        if (_range == range || _isActionRunning) return;
        _range = range;
        UpdateRangeButtons();
        await LoadChartAsync();
    }

    private void UpdateRangeButtons()
    {
        SetSelected(_thirtyDaysButton, _range == ChartRange.ThirtyDays);
        SetSelected(_ninetyDaysButton, _range == ChartRange.NinetyDays);
        SetSelected(_twelveMonthsButton, _range == ChartRange.TwelveMonths);
    }

    private void RenderMonthlyTable()
    {
        _monthlyTable.Children.Clear();
        var table = new Grid
        {
            ColumnSpacing = 14,
            RowSpacing = 6,
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(100)),
                new ColumnDefinition(new GridLength(80)),
                new ColumnDefinition(new GridLength(90)),
                new ColumnDefinition(new GridLength(120)),
                new ColumnDefinition(new GridLength(130))
            }
        };
        AddTableCell(table, AppStrings.Month, 0, 0, true);
        AddTableCell(table, AppStrings.TotalPoints, 1, 0, true);
        AddTableCell(table, AppStrings.ActiveDays, 2, 0, true);
        AddTableCell(table, AppStrings.AverageActiveDay, 3, 0, true);
        AddTableCell(table, AppStrings.AverageCalendarDay, 4, 0, true);
        int row = 1;
        foreach (var month in _monthlyAverages)
        {
            AddTableCell(table, month.Month.ToString("MM/yyyy"), 0, row);
            AddTableCell(table, month.TotalPoints.ToString(), 1, row);
            AddTableCell(table, month.ActiveDays.ToString(), 2, row);
            AddTableCell(table, month.AveragePerActiveDay.ToString("0.0"), 3, row);
            AddTableCell(table, month.AveragePerCalendarDay.ToString("0.0"), 4, row);
            row++;
        }
        _monthlyTable.Children.Add(table);
        if (_monthlyAverages.Count == 0)
        {
            _monthlyTable.Children.Add(new Label
            {
                Text = AppStrings.NoPointHistory,
                TextColor = Color.FromArgb("#AAAAAA")
            });
        }
    }

    private void RenderRules()
    {
        _ruleList.Children.Clear();
        _ruleActionButtons.Clear();
        if (_rules.Count == 0)
            _ruleList.Children.Add(new Label { Text = AppStrings.RewardNoRules, TextColor = Colors.White });
        foreach (var rule in _rules)
        {
            string trigger = rule.TriggerCode == RewardTriggerCodes.Live
                ? AppStrings.RewardLive
                : $"{AppStrings.RewardOnChecklist}: {(rule.ChecklistSection == ShiftChecklistSections.Start ? AppStrings.StartOfShift : AppStrings.EndOfShift)}";
            var label = new Label
            {
                Text = AppStrings.RewardRuleWithStatus(AppStrings.RewardRuleDetails(rule.RuleType,
                    StatName(rule.StatCode),
                    StatName(rule.DenominatorStatCode),
                    rule.RuleType == RewardRuleTypes.DailyGoal ? rule.TargetPercentage : rule.Percentage,
                    rule.PointsPerPercentagePoint, rule.MinimumPercentage, rule.FlatBonus,
                    rule.TargetCount, rule.GoalPoints, rule.PointsPerUnit,
                    rule.MaximumPercentage),
                    trigger, rule.IsEnabled),
                TextColor = Colors.White,
                LineBreakMode = LineBreakMode.WordWrap
            };
            var actions = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap, AlignItems = FlexAlignItems.Center };
            var enabled = new Switch { IsToggled = rule.IsEnabled };
            enabled.Toggled += async (_, e) =>
            {
                if (_isActionRunning) return;
                await RunRuleActionAsync(async () =>
                {
                    rule.IsEnabled = e.Value;
                    await _points.UpdateRuleAsync(_clientDb, _username, rule);
                });
            };
            actions.Children.Add(enabled);
            var edit = CreateSecondaryButton(AppStrings.Edit);
            edit.Clicked += async (_, _) => await EditRuleAsync(rule);
            actions.Children.Add(edit);
            var up = CreateSecondaryButton(AppStrings.MoveUp);
            up.Clicked += async (_, _) => await RunRuleActionAsync(() => _points.MoveRuleAsync(_clientDb, _username, rule.Id, -1));
            actions.Children.Add(up);
            var down = CreateSecondaryButton(AppStrings.MoveDown);
            down.Clicked += async (_, _) => await RunRuleActionAsync(() => _points.MoveRuleAsync(_clientDb, _username, rule.Id, 1));
            actions.Children.Add(down);
            var delete = CreateSecondaryButton(AppStrings.Delete);
            delete.Clicked += async (_, _) =>
            {
                if (_isActionRunning) return;
                if (await DisplayAlert(AppStrings.Delete, AppStrings.RewardDeleteRule, AppStrings.Delete, AppStrings.Cancel))
                    await RunRuleActionAsync(() => _points.DeleteRuleAsync(_clientDb, _username, rule.Id));
            };
            actions.Children.Add(delete);
            _ruleActionButtons.AddRange([edit, up, down, delete]);
            var content = new VerticalStackLayout { Spacing = 8 };
            content.Children.Add(label);
            if (!string.IsNullOrWhiteSpace(rule.Purpose))
                content.Children.Add(new Label { Text = AppStrings.RewardPurposeLine(rule.Purpose),
                    TextColor = Color.FromArgb("#D7D7E8"), LineBreakMode = LineBreakMode.WordWrap });
            content.Children.Add(actions);
            _ruleList.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#24243A"), BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8, Padding = new Thickness(12), HasShadow = false,
                Content = content
            });
        }
    }

    private string StatName(string code) =>
        RewardStatCodes.TryGetChecklistItemId(code, out _) ||
        RewardStatCodes.TryGetChecklistNumberId(code, out _) ||
        RewardStatCodes.TryGetSaleTypeId(code, out _)
            ? _statOptions.FirstOrDefault(option => option.Code == code)?.Name ?? code
            : AppStrings.RewardStatName(code);

    private async Task EditRuleAsync(RewardRule? existing)
    {
        if (_isActionRunning) return;
        string[] typeNames = [AppStrings.RewardTypePerUnit, AppStrings.RewardTypePercent,
            AppStrings.RewardTypeRatio, AppStrings.RewardTypeGoal];
        string[] typeCodes = [RewardRuleTypes.PerUnit, RewardRuleTypes.PercentOfStat,
            RewardRuleTypes.Ratio, RewardRuleTypes.DailyGoal];
        string? selectedType = await DisplayActionSheet(AppStrings.RewardChooseType,
            AppStrings.Cancel, null, typeNames);
        int typeIndex = Array.IndexOf(typeNames, selectedType);
        if (typeIndex < 0) return;
        string type = typeCodes[typeIndex];
        var statOptions = (await _points.GetStatOptionsAsync(_clientDb, _username))
            .Where(option => option.IsSelectable).ToList();
        string[] statNames = statOptions.Select(option => option.PickerName).ToArray();
        string? selectedStat = await DisplayActionSheet(
            type == RewardRuleTypes.Ratio ? AppStrings.RewardChooseNumerator : AppStrings.RewardChooseStat,
            AppStrings.Cancel, null, statNames);
        int statIndex = Array.IndexOf(statNames, selectedStat);
        if (statIndex < 0) return;
        var rule = new RewardRule
        {
            Id = existing?.Id ?? 0,
            IsEnabled = existing?.IsEnabled ?? true,
            RuleType = type,
            StatCode = statOptions[statIndex].Code
        };
        if (type == RewardRuleTypes.Ratio)
        {
            string? denominator = await DisplayActionSheet(AppStrings.RewardChooseDenominator,
                AppStrings.Cancel, null, statNames);
            int index = Array.IndexOf(statNames, denominator);
            if (index < 0) return;
            rule.DenominatorStatCode = statOptions[index].Code;
        }
        string[] triggerNames = [AppStrings.RewardLive, AppStrings.RewardOnChecklist];
        string? selectedTrigger = await DisplayActionSheet(AppStrings.RewardChooseTrigger,
            AppStrings.Cancel, null, triggerNames);
        int triggerIndex = Array.IndexOf(triggerNames, selectedTrigger);
        if (triggerIndex < 0) return;
        rule.TriggerCode = triggerIndex == 0 ? RewardTriggerCodes.Live : RewardTriggerCodes.Checklist;
        if (triggerIndex == 1)
        {
            string[] sectionNames = [AppStrings.StartOfShift, AppStrings.EndOfShift];
            string? selectedSection = await DisplayActionSheet(AppStrings.RewardChooseChecklist,
                AppStrings.Cancel, null, sectionNames);
            int sectionIndex = Array.IndexOf(sectionNames, selectedSection);
            if (sectionIndex < 0) return;
            rule.ChecklistSection = sectionIndex == 0 ? ShiftChecklistSections.Start : ShiftChecklistSections.End;
        }
        switch (type)
        {
            case RewardRuleTypes.PerUnit:
                var perUnit = await PromptIntegerAsync(AppStrings.RewardPointsPerUnit,
                    existing?.PointsPerUnit ?? 1);
                if (!perUnit.HasValue) return;
                rule.PointsPerUnit = perUnit.Value;
                break;
            case RewardRuleTypes.PercentOfStat:
                var percentage = await PromptDecimalAsync(AppStrings.RewardPercentage,
                    string.IsNullOrEmpty(existing?.Percentage) ? "50" : existing.Percentage);
                if (percentage == null) return;
                rule.Percentage = percentage;
                break;
            case RewardRuleTypes.Ratio:
                var rate = await PromptDecimalAsync(
                    AppStrings.RewardPointsPerPercentagePoint,
                    string.IsNullOrEmpty(existing?.PointsPerPercentagePoint) ? "1" : existing.PointsPerPercentagePoint);
                if (rate == null) return;
                rule.PointsPerPercentagePoint = rate;
                var minimum = await PromptDecimalAsync(
                    AppStrings.RewardMinimumPercentage, existing?.MinimumPercentage ?? "",
                    optional: true);
                if (minimum == null) return;
                rule.MinimumPercentage = minimum;
                var maximum = await PromptDecimalAsync(
                    AppStrings.RewardMaximumPercentage,
                    existing?.MaximumPercentage ?? "", optional: true);
                if (maximum == null) return;
                rule.MaximumPercentage = maximum;
                if (rule.MinimumPercentage.Length > 0)
                {
                    var bonus = await PromptIntegerAsync(AppStrings.RewardFlatBonus,
                        existing?.FlatBonus ?? 0);
                    if (!bonus.HasValue) return;
                    rule.FlatBonus = bonus.Value;
                }
                break;
            case RewardRuleTypes.DailyGoal:
                var target = await PromptIntegerAsync(AppStrings.RewardDailyTarget,
                    existing?.TargetCount > 0 ? existing.TargetCount : 10);
                if (!target.HasValue) return;
                if (target.Value <= 0)
                {
                    await DisplayAlert(AppStrings.Error, AppStrings.RewardTargetInvalid, AppStrings.Ok);
                    return;
                }
                rule.TargetCount = target.Value;
                var threshold = await PromptDecimalAsync(AppStrings.RewardGoalThreshold,
                    string.IsNullOrEmpty(existing?.TargetPercentage) ? "100" : existing.TargetPercentage);
                if (threshold == null) return;
                rule.TargetPercentage = threshold;
                var goalPoints = await PromptIntegerAsync(AppStrings.RewardGoalPoints,
                    existing?.GoalPoints ?? 1);
                if (!goalPoints.HasValue) return;
                rule.GoalPoints = goalPoints.Value;
                break;
        }
        string? purpose = await DisplayPromptAsync(AppStrings.RewardRules, AppStrings.RewardPurpose,
            AppStrings.Save, AppStrings.Cancel, initialValue: existing?.Purpose ?? "");
        if (purpose == null) return;
        rule.Purpose = purpose;
        await RunRuleActionAsync(async () =>
        {
            if (existing == null)
                await _points.AddRuleAsync(_clientDb, _username, rule);
            else
                await _points.UpdateRuleAsync(_clientDb, _username, rule);
        });
    }

    private async Task CopyDiscussionAsync()
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        try
        {
            string package = await new PointsDiscussionService(_clientDb, _points, _username).BuildPackageAsync();
            string? copied = await SalesGameTextPage.ShowAsync(Navigation,
                () => AppStrings.RewardDiscussionPreview, package, true, () => AppStrings.RewardDiscussionCopy);
            if (copied != null)
            {
                await Clipboard.Default.SetTextAsync(copied);
                await DisplayAlert(AppStrings.PointsTitle, AppStrings.SalesGameCopied, AppStrings.Ok);
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Points.DiscussionCopy] {exception}");
            await DisplayAlert(AppStrings.Error, AppStrings.CommandOperationFailed, AppStrings.Ok);
        }
        finally { _isActionRunning = false; }
    }

    private async Task PasteDiscussionAsync()
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        try
        {
            string? text = await SalesGameTextPage.ShowAsync(Navigation,
                () => AppStrings.RewardDiscussionPaste, "", false, () => AppStrings.CommandPreview);
            if (text != null)
                await DiagnosticNavigation.PushAsync(Navigation,
                    new CommandsPage(_clientDb, _points, _username, text, true));
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Points.DiscussionPaste] {exception}");
            await DisplayAlert(AppStrings.Error, AppStrings.CommandOperationFailed, AppStrings.Ok);
        }
        finally { _isActionRunning = false; }
    }

    private async Task<int?> PromptIntegerAsync(string label, int initial)
    {
        string? text = await DisplayPromptAsync(AppStrings.RewardRules, label,
            AppStrings.Save, AppStrings.Cancel,
            initialValue: initial.ToString(CultureInfo.InvariantCulture), keyboard: Keyboard.Default);
        if (text == null) return null;
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int value) ||
            int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return value;
        await DisplayAlert(AppStrings.Error, AppStrings.RewardNumberInvalid, AppStrings.Ok);
        return null;
    }

    private async Task<string?> PromptDecimalAsync(string label, string initial,
        bool optional = false)
    {
        string? text = await DisplayPromptAsync(AppStrings.RewardRules, label,
            AppStrings.Save, AppStrings.Cancel, initialValue: initial,
            keyboard: Keyboard.Default);
        if (text == null) return null;
        if (optional && string.IsNullOrWhiteSpace(text)) return "";
        if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out decimal value) ||
            decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return value.ToString(CultureInfo.InvariantCulture);
        await DisplayAlert(AppStrings.Error, AppStrings.RewardNumberInvalid, AppStrings.Ok);
        return null;
    }

    private async Task RunRuleActionAsync(Func<Task> action)
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        SetActionsEnabled(false);
        try
        {
            await action();
            await LoadAsync();
        }
        finally
        {
            _isActionRunning = false;
            SetActionsEnabled(true);
        }
    }

    private async void HandlePointsChanged(string username)
    {
        if (username != _username || !_isListening) return;
        await MainThread.InvokeOnMainThreadAsync(LoadAsync);
    }

    private void SetActionsEnabled(bool enabled)
    {
        _addRuleButton.IsEnabled = enabled;
        foreach (var button in _ruleActionButtons)
            button.IsEnabled = enabled;
    }

    private static void AddTableCell(
        Grid table,
        string text,
        int column,
        int row,
        bool heading = false)
    {
        table.Add(new Label
        {
            Text = text,
            TextColor = heading ? Colors.White : Color.FromArgb("#D0D0D0"),
            FontAttributes = heading ? FontAttributes.Bold : FontAttributes.None,
            FontSize = 12
        }, column, row);
    }

    private static Label CreateHeading() => new()
    {
        FontSize = 22,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White
    };

    private static Button CreateRangeButton() => new()
    {
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 7,
        FontSize = 12
    };

    private static Button CreatePrimaryButton() => new()
    {
        BackgroundColor = Color.FromArgb("#1565C0"),
        TextColor = Colors.White,
        CornerRadius = 8,
        HorizontalOptions = LayoutOptions.Start
    };

    private static Button CreateSecondaryButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 6,
        FontSize = 11,
        Padding = new Thickness(8, 0)
    };

    private static void SetSelected(Button button, bool selected) =>
        button.BackgroundColor = selected
            ? Color.FromArgb("#1565C0")
            : Color.FromArgb("#424242");
}
