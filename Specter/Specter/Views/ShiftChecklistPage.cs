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
    private List<ShiftChecklistItem> _items = new();
    private HashSet<int> _checkedItemIds = new();

    public ShiftChecklistPage(ClientDatabaseService clientDb, StylePresetService stylePresets, string username)
    {
        _clientDb = clientDb;
        _stylePresets = stylePresets;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _startButton = CreateSectionButton();
        _endButton = CreateSectionButton();
        _startButton.Clicked += async (_, _) => await OpenSectionAsync(ShiftChecklistSections.Start);
        _endButton.Clicked += async (_, _) => await OpenSectionAsync(ShiftChecklistSections.End);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24),
                Spacing = 16,
                Children = { _startButton, _endButton }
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
        Title = AppStrings.ShiftChecklistTitle;
        UpdateButtons();
    }

    private async Task LoadAsync()
    {
        _items = await _clientDb.GetShiftChecklistItemsAsync(_username);
        _checkedItemIds = (await _clientDb.GetCheckedShiftChecklistItemIdsAsync(
            _username, DateTime.Today)).ToHashSet();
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
        button.Text = AppStrings.ChecklistSectionButton(sectionName, done, sectionItems.Count);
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
}

public class ShiftChecklistSectionPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly StylePresetService _stylePresets;
    private readonly string _username;
    private readonly string _section;
    private readonly Label _progress;
    private readonly Entry _addEntry;
    private readonly Button _addButton;
    private readonly VerticalStackLayout _list;
    private List<ShiftChecklistItem> _items = new();
    private List<StylePreset> _presets = new();
    private HashSet<int> _checkedItemIds = new();

    public ShiftChecklistSectionPage(
        ClientDatabaseService clientDb,
        StylePresetService stylePresets,
        string username,
        string section)
    {
        _clientDb = clientDb;
        _stylePresets = stylePresets;
        _username = username;
        _section = section;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _progress = new Label { FontSize = 14, TextColor = Color.FromArgb("#90CAF9") };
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
                Children = { _progress, _list, addRow }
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
        RenderList();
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
        editButton.Clicked += async (_, _) => await ShowItemOptionsAsync(item);
        var deleteButton = CreateItemButton(AppStrings.Delete);
        deleteButton.Clicked += async (_, _) =>
        {
            await _clientDb.DeleteShiftChecklistItemAsync(item.Id, _username);
            await LoadAsync();
        };

        var actions = new HorizontalStackLayout
        {
            Spacing = 4,
            Children = { upButton, downButton, editButton, deleteButton }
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

    private async Task ShowItemOptionsAsync(ShiftChecklistItem item)
    {
        string? choice = await DisplayActionSheet(
            AppStrings.ChecklistItemOptions,
            AppStrings.Cancel,
            null,
            AppStrings.EditText,
            AppStrings.ChooseStylePreset,
            AppStrings.CustomColors,
            AppStrings.ClearStyle);

        if (choice == AppStrings.EditText)
        {
            string? updatedText = await DisplayPromptAsync(
                AppStrings.EditChecklistItem,
                AppStrings.ChecklistItemText,
                AppStrings.Save,
                AppStrings.Cancel,
                initialValue: item.Text);
            if (updatedText == null) return;
            await _clientDb.UpdateShiftChecklistItemAsync(item.Id, _username, updatedText);
        }
        else if (choice == AppStrings.ChooseStylePreset)
        {
            if (_presets.Count == 0)
            {
                await DisplayAlert(AppStrings.StylePresetsHeading, AppStrings.NoStylePresets, AppStrings.Ok);
                return;
            }
            var picker = new StylePresetPickerPage(_presets);
            await Navigation.PushAsync(picker);
            var preset = await picker.GetResultAsync();
            if (preset == null) return;
            await _clientDb.SetShiftChecklistItemStyleAsync(item.Id, _username, preset.Id, null, null);
        }
        else if (choice == AppStrings.CustomColors)
        {
            var current = _stylePresets.Resolve(
                item.StylePresetId, item.CustomFillColor, item.CustomFontColor, _presets);
            var colorPage = new ColorSelectionPage(
                current?.FillColor ?? "#2A2A3E",
                current?.FontColor ?? "#FFFFFF",
                allowSaveAsPreset: true);
            await Navigation.PushAsync(colorPage);
            var result = await colorPage.GetResultAsync();
            if (result == null) return;

            if (result.SaveAsPreset)
            {
                var preset = await _stylePresets.AddPresetAsync(
                    _username, result.PresetName, result.FillColor, result.FontColor);
                await _clientDb.SetShiftChecklistItemStyleAsync(item.Id, _username, preset.Id, null, null);
            }
            else
            {
                await _clientDb.SetShiftChecklistItemStyleAsync(
                    item.Id, _username, null, result.FillColor, result.FontColor);
            }
        }
        else if (choice == AppStrings.ClearStyle)
        {
            await _clientDb.SetShiftChecklistItemStyleAsync(item.Id, _username, null, null, null);
        }
        else
        {
            return;
        }

        await LoadAsync();
    }

    private void UpdateProgress()
    {
        int done = _items.Count(item => _checkedItemIds.Contains(item.Id));
        _progress.Text = AppStrings.ChecklistProgress(done, _items.Count);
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
