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
        await Navigation.PushAsync(new ShiftChecklistSectionPage(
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
        _presets = await _stylePresets.GetPresetsAsync(_username);
        _streak = await _clientDb.GetShiftChecklistSectionStreakAsync(
            _username, _section);
        _rewardPreview = await _points.GetChecklistPreviewAsync(
            _clientDb, _username, _section);
        RenderRewards();
        RenderList();
    }

    private async Task AddItemAsync()
    {
        await _clientDb.AddShiftChecklistItemAsync(_username, _section, _addEntry.Text ?? "");
        _addEntry.Text = "";
        await LoadAsync();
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
        var checkBox = new CheckBox
        {
            IsChecked = _checkedItemIds.Contains(item.Id),
            VerticalOptions = LayoutOptions.Center
        };
        checkBox.CheckedChanged += async (_, e) =>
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

        var textLabel = new Label
        {
            Text = item.Text,
            FontSize = 15,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.WordWrap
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
        editButton.Clicked += async (_, _) => await EditItemTextAsync(item);
        var colorsButton = CreateItemButton(AppStrings.Colors);
        colorsButton.Clicked += async (_, _) => await SetItemStyleAsync(item);
        var deleteButton = CreateItemButton(AppStrings.Delete);
        deleteButton.Clicked += async (_, _) =>
        {
            await _clientDb.DeleteShiftChecklistItemAsync(item.Id, _username);
            await LoadAsync();
        };

        var actions = new HorizontalStackLayout
        {
            Spacing = 4,
            Children = { upButton, downButton, editButton, colorsButton, deleteButton }
        };
        var row = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        row.Add(checkBox, 0, 0);
        row.Add(textLabel, 1, 0);
        row.Add(actions, 2, 0);

        var card = new Frame
        {
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(10),
            HasShadow = false,
            Content = row
        };
        var resolved = _stylePresets.Resolve(
            item.StylePresetId, item.CustomFillColor, item.CustomFontColor, _presets);
        StyleColorHelper.Apply(
            card, [textLabel], resolved, Color.FromArgb("#2A2A3E"), Colors.White);
        return card;
    }

    private async Task EditItemTextAsync(ShiftChecklistItem item)
    {
        string? updatedText = await DisplayPromptAsync(
            AppStrings.EditChecklistItem,
            AppStrings.ChecklistItemText,
            AppStrings.Save,
            AppStrings.Cancel,
            initialValue: item.Text);
        if (updatedText == null) return;
        await _clientDb.UpdateShiftChecklistItemAsync(item.Id, _username, updatedText);
        await LoadAsync();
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
                        AppStrings.RewardStatName(preview.Rule.StatCode),
                        preview.Units, preview.Rule.PointsPerUnit, preview.Points)
                    : AppStrings.RewardDailyAwardDetails(preview.Rule.RuleType,
                        AppStrings.RewardStatName(preview.Rule.StatCode), preview.Units,
                        AppStrings.RewardStatName(preview.Rule.DenominatorStatCode),
                        preview.DenominatorCount, preview.RatioPercent,
                        preview.Rule.TargetCount, preview.Points,
                        preview.Rule.Percentage, preview.Rule.PointsPerPercentagePoint,
                        preview.Rule.TargetPercentage),
                TextColor = Color.FromArgb("#90CAF9")
            });
    }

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
