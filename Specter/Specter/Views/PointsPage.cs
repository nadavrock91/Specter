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
    private readonly VerticalStackLayout _ruleList;
    private readonly Label _breakdownHeading;
    private readonly VerticalStackLayout _breakdownList;
    private ChartRange _range = ChartRange.ThirtyDays;
    private IReadOnlyList<DailyPointTotal> _chartData = [];
    private IReadOnlyList<MonthlyPointAverage> _monthlyAverages = [];
    private IReadOnlyList<RewardRule> _rules = [];
    private IReadOnlyList<RulePointBreakdown> _breakdown = [];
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
        _ruleList = new VerticalStackLayout { Spacing = 10 };
        _breakdownHeading = CreateHeading();
        _breakdownList = new VerticalStackLayout { Spacing = 6 };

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
                    _monthlyHeading,
                    new ScrollView
                    {
                        Orientation = ScrollOrientation.Horizontal,
                        Content = _monthlyTable
                    },
                    _scoringHeading,
                    _addRuleButton,
                    _ruleList,
                    _breakdownHeading,
                    _breakdownList
                }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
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
        _addRuleButton.Text = AppStrings.RewardAddRule;
        _breakdownHeading.Text = AppStrings.RewardTodayBreakdown;
        UpdateRangeButtons();
        RenderMonthlyTable();
        RenderRules();
        RenderBreakdown();
    }

    private async Task LoadAsync()
    {
        await LoadChartAsync();
        _monthlyAverages = await _points.GetMonthlyAveragesAsync(_clientDb, _username);
        _rules = await _points.GetRulesAsync(_clientDb, _username);
        _breakdown = await _points.GetTodayBreakdownAsync(_clientDb, _username);
        RenderMonthlyTable();
        RenderRules();
        RenderBreakdown();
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
                Text = AppStrings.RewardRuleLine(AppStrings.RewardStatName(rule.StatCode),
                    rule.PointsPerUnit, trigger, rule.IsEnabled),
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
            _ruleList.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#24243A"), BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8, Padding = new Thickness(12), HasShadow = false,
                Content = new VerticalStackLayout { Spacing = 8, Children = { label, actions } }
            });
        }
    }

    private void RenderBreakdown()
    {
        _breakdownList.Children.Clear();
        if (_breakdown.Count == 0)
        {
            _breakdownList.Children.Add(new Label { Text = AppStrings.NoPointHistory, TextColor = Colors.White });
            return;
        }
        foreach (var item in _breakdown)
            _breakdownList.Children.Add(new Label
            {
                Text = AppStrings.RewardAwardLine(AppStrings.RewardStatName(item.StatCode),
                    item.Units, item.Points),
                TextColor = Color.FromArgb("#90CAF9")
            });
    }

    private async Task EditRuleAsync(RewardRule? existing)
    {
        if (_isActionRunning) return;
        string[] statNames = RewardStatCodes.Available.Select(AppStrings.RewardStatName).ToArray();
        string? selectedStat = await DisplayActionSheet(AppStrings.RewardChooseStat,
            AppStrings.Cancel, null, statNames);
        int statIndex = Array.IndexOf(statNames, selectedStat);
        if (statIndex < 0) return;
        string[] triggerNames = [AppStrings.RewardLive, AppStrings.RewardOnChecklist];
        string? selectedTrigger = await DisplayActionSheet(AppStrings.RewardChooseTrigger,
            AppStrings.Cancel, null, triggerNames);
        int triggerIndex = Array.IndexOf(triggerNames, selectedTrigger);
        if (triggerIndex < 0) return;
        string section = "";
        if (triggerIndex == 1)
        {
            string[] sectionNames = [AppStrings.StartOfShift, AppStrings.EndOfShift];
            string? selectedSection = await DisplayActionSheet(AppStrings.RewardChooseChecklist,
                AppStrings.Cancel, null, sectionNames);
            int sectionIndex = Array.IndexOf(sectionNames, selectedSection);
            if (sectionIndex < 0) return;
            section = sectionIndex == 0 ? ShiftChecklistSections.Start : ShiftChecklistSections.End;
        }
        string? pointsText = await DisplayPromptAsync(AppStrings.RewardRules,
            AppStrings.RewardPointsPerUnit, AppStrings.Save, AppStrings.Cancel,
            initialValue: existing?.PointsPerUnit.ToString() ?? "1", keyboard: Keyboard.Default);
        if (pointsText == null) return;
        if (!int.TryParse(pointsText, out int points))
        {
            await DisplayAlert(AppStrings.Error, AppStrings.PointsMustBeNumber, AppStrings.Ok);
            return;
        }
        string stat = RewardStatCodes.Available[statIndex];
        string trigger = triggerIndex == 0 ? RewardTriggerCodes.Live : RewardTriggerCodes.Checklist;
        await RunRuleActionAsync(async () =>
        {
            if (existing == null)
                await _points.AddRuleAsync(_clientDb, _username, stat, trigger, section, points);
            else
            {
                existing.StatCode = stat;
                existing.TriggerCode = trigger;
                existing.ChecklistSection = section;
                existing.PointsPerUnit = points;
                await _points.UpdateRuleAsync(_clientDb, _username, existing);
            }
        });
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
