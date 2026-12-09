using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class ShiftChecklistPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Label _startHeading;
    private readonly Label _endHeading;
    private readonly Label _startProgress;
    private readonly Label _endProgress;
    private readonly Entry _startAddEntry;
    private readonly Entry _endAddEntry;
    private readonly Button _startAddButton;
    private readonly Button _endAddButton;
    private readonly VerticalStackLayout _startList;
    private readonly VerticalStackLayout _endList;
    private List<ShiftChecklistItem> _items = new();
    private HashSet<int> _checkedItemIds = new();

    public ShiftChecklistPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _startHeading = CreateSectionHeading();
        _endHeading = CreateSectionHeading();
        _startProgress = CreateProgressLabel();
        _endProgress = CreateProgressLabel();
        _startAddEntry = CreateAddEntry();
        _endAddEntry = CreateAddEntry();
        _startAddButton = CreateAddButton();
        _endAddButton = CreateAddButton();
        _startList = new VerticalStackLayout { Spacing = 8 };
        _endList = new VerticalStackLayout { Spacing = 8 };

        _startAddButton.Clicked += async (_, _) =>
            await AddItemAsync(ShiftChecklistSections.Start, _startAddEntry);
        _endAddButton.Clicked += async (_, _) =>
            await AddItemAsync(ShiftChecklistSections.End, _endAddEntry);

        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 16,
                Children =
                {
                    CreateSection(
                        _startHeading,
                        _startProgress,
                        _startList,
                        _startAddEntry,
                        _startAddButton),
                    CreateSection(
                        _endHeading,
                        _endProgress,
                        _endList,
                        _endAddEntry,
                        _endAddButton)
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

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ShiftChecklistTitle;
        _startHeading.Text = AppStrings.StartOfShift;
        _endHeading.Text = AppStrings.EndOfShift;
        _startAddEntry.Placeholder = AppStrings.ChecklistAddPlaceholder;
        _endAddEntry.Placeholder = AppStrings.ChecklistAddPlaceholder;
        _startAddButton.Text = AppStrings.AddBtn;
        _endAddButton.Text = AppStrings.AddBtn;
        RenderLists();
    }

    private async Task LoadAsync()
    {
        _items = await _clientDb.GetShiftChecklistItemsAsync(_username);
        _checkedItemIds = (await _clientDb.GetCheckedShiftChecklistItemIdsAsync(
            _username, DateTime.Today)).ToHashSet();
        RenderLists();
    }

    private async Task AddItemAsync(string section, Entry entry)
    {
        await _clientDb.AddShiftChecklistItemAsync(
            _username, section, entry.Text ?? "");
        entry.Text = "";
        await LoadAsync();
    }

    private void RenderLists()
    {
        RenderSection(_startList, ShiftChecklistSections.Start);
        RenderSection(_endList, ShiftChecklistSections.End);
        UpdateProgress();
    }

    private void RenderSection(VerticalStackLayout list, string section)
    {
        list.Children.Clear();
        foreach (var item in _items
            .Where(candidate => candidate.Section == section)
            .OrderBy(candidate => candidate.SortOrder)
            .ThenBy(candidate => candidate.Id))
        {
            var checkBox = new CheckBox
            {
                IsChecked = _checkedItemIds.Contains(item.Id),
                VerticalOptions = LayoutOptions.Center
            };
            checkBox.CheckedChanged += async (_, e) =>
            {
                await _clientDb.SetShiftChecklistItemCheckedAsync(
                    item.Id, _username, DateTime.Today, e.Value);
                if (e.Value)
                    _checkedItemIds.Add(item.Id);
                else
                    _checkedItemIds.Remove(item.Id);
                UpdateProgress();
            };

            var textLabel = new Label
            {
                Text = item.Text,
                TextColor = Colors.White,
                FontSize = 15,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.WordWrap
            };

            var upButton = CreateItemButton(AppStrings.MoveUp);
            upButton.Clicked += async (_, _) =>
            {
                await _clientDb.MoveShiftChecklistItemAsync(
                    item.Id, _username, -1);
                await LoadAsync();
            };

            var downButton = CreateItemButton(AppStrings.MoveDown);
            downButton.Clicked += async (_, _) =>
            {
                await _clientDb.MoveShiftChecklistItemAsync(
                    item.Id, _username, 1);
                await LoadAsync();
            };

            var editButton = CreateItemButton(AppStrings.Edit);
            editButton.Clicked += async (_, _) =>
            {
                string? updatedText = await DisplayPromptAsync(
                    AppStrings.EditChecklistItem,
                    AppStrings.ChecklistItemText,
                    AppStrings.Save,
                    AppStrings.Cancel,
                    initialValue: item.Text);
                if (updatedText == null) return;
                await _clientDb.UpdateShiftChecklistItemAsync(
                    item.Id, _username, updatedText);
                await LoadAsync();
            };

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

            list.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(10),
                HasShadow = false,
                Content = row
            });
        }
    }

    private void UpdateProgress()
    {
        UpdateSectionProgress(_startProgress, ShiftChecklistSections.Start);
        UpdateSectionProgress(_endProgress, ShiftChecklistSections.End);
    }

    private void UpdateSectionProgress(Label label, string section)
    {
        var sectionItems = _items
            .Where(item => item.Section == section)
            .ToList();
        int done = sectionItems.Count(item => _checkedItemIds.Contains(item.Id));
        label.Text = AppStrings.ChecklistProgress(done, sectionItems.Count);
    }

    private static Frame CreateSection(
        Label heading,
        Label progress,
        VerticalStackLayout list,
        Entry addEntry,
        Button addButton)
    {
        var addRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        addRow.Add(addEntry, 0, 0);
        addRow.Add(addButton, 1, 0);

        return new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 10,
                Children = { heading, progress, list, addRow }
            }
        };
    }

    private static Label CreateSectionHeading() => new()
    {
        FontSize = 20,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White
    };

    private static Label CreateProgressLabel() => new()
    {
        FontSize = 13,
        TextColor = Color.FromArgb("#90CAF9")
    };

    private static Entry CreateAddEntry() => new()
    {
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        PlaceholderColor = Color.FromArgb("#888")
    };

    private static Button CreateAddButton() => new()
    {
        BackgroundColor = Color.FromArgb("#1565C0"),
        TextColor = Colors.White,
        CornerRadius = 8
    };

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
