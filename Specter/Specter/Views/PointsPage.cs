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
    private readonly Label _progressHeading;
    private readonly VerticalStackLayout _progressList;
    private readonly Label _breakdownHeading;
    private readonly VerticalStackLayout _breakdownList;
    private ChartRange _range = ChartRange.ThirtyDays;
    private IReadOnlyList<DailyPointTotal> _chartData = [];
    private IReadOnlyList<MonthlyPointAverage> _monthlyAverages = [];
    private IReadOnlyList<RewardRule> _rules = [];
    private IReadOnlyList<RewardStatOption> _statOptions = [];
    private IReadOnlyList<TodayRuleProgress> _progress = [];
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
        _discussionHelp = new Label { TextColor = Color.FromArgb("#D7D7E8"), LineBreakMode = LineBreakMode.WordWrap };
        _copyDiscussionButton = CreateSecondaryButton("");
        _pasteDiscussionButton = CreateSecondaryButton("");
        _copyDiscussionButton.Clicked += async (_, _) => await CopyDiscussionAsync();
        _pasteDiscussionButton.Clicked += async (_, _) => await PasteDiscussionAsync();
        _ruleList = new VerticalStackLayout { Spacing = 10 };
        _progressHeading = CreateHeading();
        _progressList = new VerticalStackLayout { Spacing = 6 };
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
                    _discussionHelp,
                    new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
                        Children = { _copyDiscussionButton, _pasteDiscussionButton } },
                    _addRuleButton,
                    _ruleList,
                    _progressHeading,
                    _progressList,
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
        if (!await WaitForAppearingNavigationAsync()) return;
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
        _progressHeading.Text = AppStrings.RewardTodayProgress;
        _breakdownHeading.Text = AppStrings.RewardTodayBreakdown;
        UpdateRangeButtons();
        RenderMonthlyTable();
        RenderRules();
        RenderProgress();
        RenderBreakdown();
    }

    private async Task LoadAsync()
    {
        await LoadChartAsync();
        _monthlyAverages = await _points.GetMonthlyAveragesAsync(_clientDb, _username);
        _statOptions = await _points.GetStatOptionsAsync(_clientDb, _username);
        _rules = await _points.GetRulesAsync(_clientDb, _username);
        _progress = await _points.GetTodayRuleProgressAsync(_clientDb, _username);
        _breakdown = await _points.GetTodayBreakdownAsync(_clientDb, _username);
        RenderMonthlyTable();
        RenderRules();
        RenderProgress();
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
                Text = item.RuleType is RewardRuleTypes.PercentOfStat or RewardRuleTypes.Ratio or RewardRuleTypes.DailyGoal
                    ? AppStrings.RewardDailyAwardDetails(item.RuleType,
                        StatName(item.StatCode), item.Units,
                        StatName(item.DenominatorStatCode),
                        item.DenominatorCount, item.RatioPercent, item.TargetCount, item.Points,
                        item.Percentage, item.PointsPerPercentagePoint, item.TargetPercentage,
                        item.MaximumPercentage)
                    : AppStrings.RewardAwardLine(StatName(item.StatCode),
                        item.Units, item.PointsPerUnit, item.Points),
                TextColor = Color.FromArgb("#90CAF9")
            });
    }

    private void RenderProgress()
    {
        _progressList.Children.Clear();
        if (_progress.Count == 0)
        {
            _progressList.Children.Add(new Label
            {
                Text = AppStrings.RewardNoRules,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }
        foreach (var item in _progress)
        {
            var rule = item.Rule;
            string line = AppStrings.RewardTodayProgressLine(rule.RuleType,
                StatName(rule.StatCode), item.Units,
                StatName(rule.DenominatorStatCode),
                item.DenominatorCount, item.RatioPercent,
                rule.TargetCount, item.GoalProgressPercent, rule.TargetPercentage,
                rule.Percentage, rule.PointsPerPercentagePoint, rule.PointsPerUnit,
                item.CalculatedPoints, item.AwardedPoints, rule.TriggerCode,
                rule.MaximumPercentage);
            _progressList.Children.Add(new Label
            {
                Text = rule.IsEnabled ? line : AppStrings.RewardDisabledProgress(line),
                TextColor = Color.FromArgb("#90CAF9"),
                LineBreakMode = LineBreakMode.WordWrap
            });
        }
    }

    private string StatName(string code) =>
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
