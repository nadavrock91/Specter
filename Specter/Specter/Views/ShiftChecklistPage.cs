using System.Globalization;
using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class ShiftChecklistPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly StylePresetService _stylePresets;
    private readonly string _username;
    private readonly Button _startButton;
    private readonly Button _endButton;
    private readonly Button _startColorsButton;
    private readonly Button _endColorsButton;
    private List<ShiftChecklistItem> _items = new();
    private List<ShiftChecklistSectionStyle> _sectionStyles = new();
    private List<StylePreset> _presets = new();
    private HashSet<int> _checkedItemIds = new();
    private int _startStreak;
    private int _endStreak;

    public ShiftChecklistPage(ClientDatabaseService clientDb, StylePresetService stylePresets, string username)
    {
        _clientDb = clientDb;
        _stylePresets = stylePresets;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _startButton = CreateSectionButton();
        _endButton = CreateSectionButton();
        _startColorsButton = CreateColorsButton();
        _endColorsButton = CreateColorsButton();
        _startButton.Clicked += async (_, _) => await OpenSectionAsync(ShiftChecklistSections.Start);
        _endButton.Clicked += async (_, _) => await OpenSectionAsync(ShiftChecklistSections.End);
        _startColorsButton.Clicked += async (_, _) => await SetSectionStyleAsync(ShiftChecklistSections.Start);
        _endColorsButton.Clicked += async (_, _) => await SetSectionStyleAsync(ShiftChecklistSections.End);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24),
                Spacing = 16,
                Children =
                {
                    CreateSectionRow(_startButton, _startColorsButton),
                    CreateSectionRow(_endButton, _endColorsButton)
                }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ShiftChecklistTitle;
        _startColorsButton.Text = AppStrings.Colors;
        _endColorsButton.Text = AppStrings.Colors;
        UpdateButtons();
    }

    private async Task LoadAsync()
    {
        _items = await _clientDb.GetShiftChecklistItemsAsync(_username);
        _checkedItemIds = (await _clientDb.GetCheckedShiftChecklistItemIdsAsync(
            _username, DateTime.Today)).ToHashSet();
        _sectionStyles = await _clientDb.GetShiftChecklistSectionStylesAsync(_username);
        _presets = await _stylePresets.GetPresetsAsync(_username);
        _startStreak = await _clientDb.GetShiftChecklistSectionStreakAsync(
            _username, ShiftChecklistSections.Start);
        _endStreak = await _clientDb.GetShiftChecklistSectionStreakAsync(
            _username, ShiftChecklistSections.End);
        UpdateButtons();
    }

    private async Task OpenSectionAsync(string section) =>
        await DiagnosticNavigation.PushAsync(Navigation, new ShiftChecklistSectionPage(
            _clientDb, _stylePresets, _username, section));

    private void UpdateButtons()
    {
        SetButtonProgress(_startButton, ShiftChecklistSections.Start, AppStrings.StartOfShift);
        SetButtonProgress(_endButton, ShiftChecklistSections.End, AppStrings.EndOfShift);
    }

    private void SetButtonProgress(Button button, string section, string sectionName)
    {
        var sectionItems = _items.Where(item => item.Section == section).ToList();
        int done = sectionItems.Count(item => _checkedItemIds.Contains(item.Id));
        int streak = section == ShiftChecklistSections.Start ? _startStreak : _endStreak;
        button.Text = AppStrings.ChecklistSectionButton(
            sectionName, done, sectionItems.Count, streak);
        var savedStyle = _sectionStyles.FirstOrDefault(style => style.Section == section);
        var resolved = _stylePresets.Resolve(
            savedStyle?.StylePresetId,
            savedStyle?.CustomFillColor,
            savedStyle?.CustomFontColor,
            _presets);
        StyleColorHelper.Apply(
            button,
            resolved,
            Color.FromArgb("#1565C0"),
            Colors.White);
    }

    private async Task SetSectionStyleAsync(string section)
    {
        var savedStyle = _sectionStyles.FirstOrDefault(style => style.Section == section);
        var selected = await StyleSelectionFlow.RunAsync(
            this,
            _stylePresets,
            _username,
            _presets,
            savedStyle?.StylePresetId,
            savedStyle?.CustomFillColor,
            savedStyle?.CustomFontColor,
            "#1565C0",
            "#FFFFFF");
        if (selected == null) return;

        await _clientDb.SetShiftChecklistSectionStyleAsync(
            _username,
            section,
            selected.StylePresetId,
            selected.CustomFillColor,
            selected.CustomFontColor);
        await LoadAsync();
    }

    private static Grid CreateSectionRow(Button sectionButton, Button colorsButton)
    {
        var row = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        row.Add(sectionButton, 0, 0);
        row.Add(colorsButton, 1, 0);
        return row;
    }

    private static Button CreateSectionButton() => new()
    {
        HeightRequest = 92,
        FontSize = 19,
        FontAttributes = FontAttributes.Bold,
        BackgroundColor = Color.FromArgb("#1565C0"),
        TextColor = Colors.White,
        CornerRadius = 10
    };

    private static Button CreateColorsButton() => new()
    {
        HeightRequest = 92,
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 8
    };
}

public class ShiftChecklistSectionPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly PointsService _points;
    private readonly StylePresetService _stylePresets;
    private readonly string _username;
    private readonly string _section;
    private readonly Label _progress;
    private readonly Label _rewardsHeading;
    private readonly VerticalStackLayout _rewards;
    private IReadOnlyList<ChecklistRulePreview> _rewardPreview = [];
    private IReadOnlyList<RewardStatOption> _statOptions = [];
    private IReadOnlyList<RewardRule> _rules = [];
    private Dictionary<int, int> _numberValues = new();
    private readonly HashSet<int> _savingNumberItemIds = [];
    private readonly Entry _addEntry;
    private readonly Button _addButton;
    private readonly VerticalStackLayout _list;
    private List<ShiftChecklistItem> _items = new();
    private List<StylePreset> _presets = new();
    private HashSet<int> _checkedItemIds = new();
    private int _streak;

    public ShiftChecklistSectionPage(
        ClientDatabaseService clientDb,
        StylePresetService stylePresets,
        string username,
        string section)
    {
        _clientDb = clientDb;
        _points = MauiProgram.AppServices?.GetService(typeof(PointsService)) as PointsService
            ?? throw new InvalidOperationException(AppStrings.RewardServiceUnavailable);
        _stylePresets = stylePresets;
        _username = username;
        _section = section;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _progress = new Label { FontSize = 14, TextColor = Color.FromArgb("#90CAF9") };
        _rewardsHeading = new Label { FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Colors.White };
        _rewards = new VerticalStackLayout { Spacing = 4 };
        _addEntry = new Entry
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888888")
        };
        _addButton = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8
        };
        _addButton.Clicked += async (_, _) => await AddItemAsync();
        _list = new VerticalStackLayout { Spacing = 8 };

        var addRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        addRow.Add(_addEntry, 0, 0);
        addRow.Add(_addButton, 1, 0);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 14,
                Children = { _progress, _rewardsHeading, _rewards, _list, addRow }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _section == ShiftChecklistSections.Start ? AppStrings.StartOfShift : AppStrings.EndOfShift;
        _addEntry.Placeholder = AppStrings.ChecklistAddPlaceholder;
        _addButton.Text = AppStrings.AddBtn;
        _rewardsHeading.Text = AppStrings.RewardChecklistPreview;
        RenderRewards();
        RenderList();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var allItems = await _clientDb.GetShiftChecklistItemsAsync(_username);
        _items = allItems
            .Where(item => item.Section == _section)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .ToList();
        _checkedItemIds = (await _clientDb.GetCheckedShiftChecklistItemIdsAsync(
            _username, DateTime.Today)).ToHashSet();
        _numberValues = (await _clientDb.GetShiftChecklistNumbersAsync(
            _username, DateTime.Today)).ToDictionary(number => number.ChecklistItemId,
                number => number.Value);
        _presets = await _stylePresets.GetPresetsAsync(_username);
        _streak = await _clientDb.GetShiftChecklistSectionStreakAsync(
            _username, _section);
        _rewardPreview = await _points.GetChecklistPreviewAsync(
            _clientDb, _username, _section);
        _statOptions = await _points.GetStatOptionsAsync(_clientDb, _username);
        _rules = await _points.GetRulesAsync(_clientDb, _username);
        RenderRewards();
        RenderList();
    }

    private async Task AddItemAsync()
    {
        var creation = new ChecklistItemCreationService(_clientDb, _points);
        bool askPoints = await creation.OffersPointsAsync(_username);
        var draft = new ShiftChecklistItem
        {
            Username = _username, Section = _section,
            Text = _addEntry.Text ?? "", ItemType = ShiftChecklistItemTypes.Tick
        };
        var editor = new ChecklistItemEditorPage(draft, [],
            async (text, type, points, doNotAskAgain) =>
            {
                await creation.CreateAsync(_username, _section, text, type,
                    points, doNotAskAgain);
                _addEntry.Text = "";
                return true;
            },
            () => Task.CompletedTask, isNew: true, askPointsOnCreate: askPoints);
        await DiagnosticNavigation.PushAsync(Navigation, editor);
    }

    private void RenderList()
    {
        _list.Children.Clear();
        foreach (var item in _items)
            _list.Children.Add(CreateItemCard(item));
        UpdateProgress();
    }

    private Frame CreateItemCard(ShiftChecklistItem item)
    {
        View? checkBox = null;
        if (item.ItemType == ShiftChecklistItemTypes.Tick)
        {
            var tick = new CheckBox
            {
                IsChecked = _checkedItemIds.Contains(item.Id),
                VerticalOptions = LayoutOptions.Center
            };
            tick.CheckedChanged += async (_, e) =>
            {
                await _clientDb.SetShiftChecklistItemCheckedAsync(item.Id, _username, DateTime.Today, e.Value);
                if (e.Value) _checkedItemIds.Add(item.Id); else _checkedItemIds.Remove(item.Id);
                _streak = await _clientDb.GetShiftChecklistSectionStreakAsync(
                    _username, _section);
                _rewardPreview = await _points.GetChecklistPreviewAsync(
                    _clientDb, _username, _section);
                RenderRewards();
                UpdateProgress();
            };
            checkBox = tick;
        }

        var textLabel = new Label
        {
            Text = item.Text,
            FontSize = 15,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.WordWrap
        };
        string itemCode = RewardStatCodes.ForChecklistItem(item.Id);
        var itemRules = _rules.Where(rule => rule.StatCode == itemCode ||
            rule.DenominatorStatCode == itemCode).ToList();
        var pointsBadge = new Label
        {
            Style = (Style)Application.Current!.Resources["ChecklistItemPointsBadgeStyle"],
            Text = itemRules.Count > 1 ? AppStrings.ChecklistItemSeveralRules :
                itemRules.SingleOrDefault() is { IsEnabled: true,
                    RuleType: RewardRuleTypes.PerUnit, TriggerCode: RewardTriggerCodes.Live } pointRule
                    ? AppStrings.ChecklistItemPointsBadge(pointRule.PointsPerUnit) : "",
            IsVisible = itemRules.Count > 1 || itemRules.SingleOrDefault() is
                { IsEnabled: true, RuleType: RewardRuleTypes.PerUnit,
                    TriggerCode: RewardTriggerCodes.Live },
            Margin = new Thickness(4, 0)
        };
        var titleRow = new FlexLayout
        {
            Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center,
            Children = { textLabel, pointsBadge }
        };

        var upButton = CreateItemButton(AppStrings.MoveUp);
        upButton.Clicked += async (_, _) =>
        {
            await _clientDb.MoveShiftChecklistItemAsync(item.Id, _username, -1);
            await LoadAsync();
        };
        var downButton = CreateItemButton(AppStrings.MoveDown);
        downButton.Clicked += async (_, _) =>
        {
            await _clientDb.MoveShiftChecklistItemAsync(item.Id, _username, 1);
            await LoadAsync();
        };
        var editButton = CreateItemButton(AppStrings.Edit);
        editButton.Clicked += async (_, _) => await EditItemAsync(item);
        var colorsButton = CreateItemButton(AppStrings.Colors);
        colorsButton.Clicked += async (_, _) => await SetItemStyleAsync(item);
        var deleteButton = CreateItemButton(AppStrings.Delete);
        deleteButton.Clicked += async (_, _) => await DeleteItemAsync(item);

        var actions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            Children = { upButton, downButton, editButton, colorsButton, deleteButton }
        };
        var row = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        if (checkBox != null)
        {
            row.ColumnDefinitions[0].Width = GridLength.Auto;
            row.ColumnDefinitions[1].Width = GridLength.Star;
            row.Add(checkBox, 0, 0);
            row.Add(titleRow, 1, 0);
        }
        else
        {
            row.Add(titleRow, 0, 0);
            var numberEntry = AppLayout.KeepLeftToRight(new Entry
            {
                WidthRequest = 108,
                Text = _numberValues.TryGetValue(item.Id, out int value)
                    ? value.ToString(CultureInfo.InvariantCulture) : "",
                Placeholder = AppStrings.ChecklistNumberPlaceholder,
                Keyboard = Keyboard.Numeric,
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                TextColor = Colors.White,
                PlaceholderColor = Color.FromArgb("#AAAAAA")
            });
            numberEntry.Completed += async (_, _) => await SaveNumberAsync(item, numberEntry.Text);
            numberEntry.Unfocused += async (_, _) => await SaveNumberAsync(item, numberEntry.Text);
            row.Add(numberEntry, 1, 0);
        }

        var card = new Frame
        {
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(10),
            HasShadow = false,
            Content = new VerticalStackLayout { Spacing = 8, Children = { row, actions } }
        };
        var resolved = _stylePresets.Resolve(
            item.StylePresetId, item.CustomFillColor, item.CustomFontColor, _presets);
        StyleColorHelper.Apply(
            card, [textLabel], resolved, Color.FromArgb("#2A2A3E"), Colors.White);
        return card;
    }

    private async Task EditItemAsync(ShiftChecklistItem item)
    {
        var rules = await _points.GetRulesUsingChecklistItemAsync(_clientDb, _username, item.Id);
        var editor = new ChecklistItemEditorPage(item, rules,
            async (text, type, points, _) =>
            {
                if (item.ItemType == ShiftChecklistItemTypes.Number && type != item.ItemType &&
                    !await ConfirmAffectedRulesAsync(item, AppStrings.Save)) return false;
                await _clientDb.UpdateShiftChecklistItemAsync(item.Id, _username, text, type);
                if (rules.Count <= 1)
                    await _points.SetChecklistItemPointsAsync(_clientDb, _username, item.Id, points);
                return true;
            },
            () => DiagnosticNavigation.PushAsync(Navigation,
                new PointsPage(_clientDb, _points, _username)));
        await DiagnosticNavigation.PushAsync(Navigation, editor);
    }

    private async Task DeleteItemAsync(ShiftChecklistItem item)
    {
        if (item.ItemType == ShiftChecklistItemTypes.Number &&
            !await ConfirmAffectedRulesAsync(item, AppStrings.Delete)) return;
        await _clientDb.DeleteShiftChecklistItemAsync(item.Id, _username);
        await LoadAsync();
    }

    private async Task<bool> ConfirmAffectedRulesAsync(ShiftChecklistItem item,
        string confirm)
    {
        var rules = await _points.GetRulesUsingNumberItemAsync(_clientDb, _username, item.Id);
        if (rules.Count == 0) return true;
        string descriptions = string.Join(Environment.NewLine, rules.Select(rule =>
            AppStrings.RewardRuleDetails(rule.RuleType, StatName(rule.StatCode),
                StatName(rule.DenominatorStatCode),
                rule.RuleType == RewardRuleTypes.DailyGoal ? rule.TargetPercentage : rule.Percentage,
                rule.PointsPerPercentagePoint, rule.MinimumPercentage, rule.FlatBonus,
                rule.TargetCount, rule.GoalPoints, rule.PointsPerUnit,
                rule.MaximumPercentage)));
        return await DisplayAlert(AppStrings.ChecklistRulesAffectedTitle,
            AppStrings.ChecklistRulesAffected(descriptions), confirm, AppStrings.Cancel);
    }

    private async Task SaveNumberAsync(ShiftChecklistItem item, string? text)
    {
        if (!_savingNumberItemIds.Add(item.Id)) return;
        try
        {
            int? value = null;
            if (!string.IsNullOrWhiteSpace(text))
            {
                if ((!int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int parsed) &&
                    !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) || parsed < 0)
                {
                    await DisplayAlert(AppStrings.Error, AppStrings.ChecklistNumberInvalid, AppStrings.Ok);
                    await LoadAsync();
                    return;
                }
                value = parsed;
            }
            int? prior = _numberValues.TryGetValue(item.Id, out int old) ? old : null;
            if (prior == value) return;
            await _clientDb.SetShiftChecklistNumberAsync(item.Id, _username, DateTime.Today, value);
            await LoadAsync();
        }
        finally { _savingNumberItemIds.Remove(item.Id); }
    }

    private async Task SetItemStyleAsync(ShiftChecklistItem item)
    {
        var selected = await StyleSelectionFlow.RunAsync(
            this,
            _stylePresets,
            _username,
            _presets,
            item.StylePresetId,
            item.CustomFillColor,
            item.CustomFontColor,
            "#2A2A3E",
            "#FFFFFF");
        if (selected == null) return;

        await _clientDb.SetShiftChecklistItemStyleAsync(
            item.Id,
            _username,
            selected.StylePresetId,
            selected.CustomFillColor,
            selected.CustomFontColor);
        await LoadAsync();
    }

    private void UpdateProgress()
    {
        int done = _items.Count(item => _checkedItemIds.Contains(item.Id));
        _progress.Text = AppStrings.ChecklistProgressWithStreak(
            done, _items.Count, _streak);
    }

    private void RenderRewards()
    {
        _rewards.Children.Clear();
        if (_rewardPreview.Count == 0)
        {
            _rewards.Children.Add(new Label
            {
                Text = AppStrings.RewardNoChecklistRules,
                TextColor = Color.FromArgb("#BDBDBD")
            });
            return;
        }
        foreach (var preview in _rewardPreview)
            _rewards.Children.Add(new Label
            {
                Text = preview.Rule.RuleType == RewardRuleTypes.PerUnit
                    ? AppStrings.RewardAwardLine(
                        StatName(preview.Rule.StatCode),
                        preview.Units, preview.Rule.PointsPerUnit, preview.Points)
                    : AppStrings.RewardDailyAwardDetails(preview.Rule.RuleType,
                        StatName(preview.Rule.StatCode), preview.Units,
                        StatName(preview.Rule.DenominatorStatCode),
                        preview.DenominatorCount, preview.RatioPercent,
                        preview.Rule.TargetCount, preview.Points,
                        preview.Rule.Percentage, preview.Rule.PointsPerPercentagePoint,
                        preview.Rule.TargetPercentage, preview.Rule.MaximumPercentage),
                TextColor = Color.FromArgb("#90CAF9")
            });
    }

    private string StatName(string code) =>
        RewardStatCodes.TryGetChecklistItemId(code, out _) ||
        RewardStatCodes.TryGetChecklistNumberId(code, out _)
            ? _statOptions.FirstOrDefault(option => option.Code == code)?.Name ?? code
            : AppStrings.RewardStatName(code);

    private static Button CreateItemButton(string text) => new()
    {
        Text = text,
        FontSize = 11,
        HeightRequest = 32,
        Padding = new Thickness(8, 0),
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 6
    };
}
