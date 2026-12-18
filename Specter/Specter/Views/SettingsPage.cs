using Specter.Services;
using Specter.Models;

namespace Specter.Views;

public class SettingsPage : LocalizedContentPage
{
    private readonly StylePresetService _stylePresets;
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Button _syncButton;
    private readonly Label _leadsHeading;
    private readonly Label _calendarExpiryLabel;
    private readonly Label _calendarExpiryStatusLabel;
    private readonly Switch _calendarExpirySwitch;
    private readonly Entry _calendarExpiryDaysEntry;
    private readonly Label _autoArchiveDaysLabel;
    private readonly Entry _autoArchiveDaysEntry;
    private readonly Label _autoArchiveNewLeadsLabel;
    private readonly Switch _autoArchiveNewLeadsSwitch;
    private readonly Button _applyAutoArchiveButton;
    private readonly Label _stylePresetsHeading;
    private readonly Button _addStylePresetButton;
    private readonly VerticalStackLayout _stylePresetList;
    private readonly Label _toolbarHeading;
    private readonly VerticalStackLayout _toolbarList;
    private readonly Button _resetToolbarButton;
    private readonly Label _categoriesHeading;
    private readonly Button _addCategoryButton;
    private readonly VerticalStackLayout _categoryList;
    private List<StylePreset> _presets = new();
    private List<AppToolbarItem> _toolbarItems = new();
    private List<ClientCategory> _categories = new();
    private bool _isCategoryActionRunning;
    private bool _isApplyingAutoArchive;
    private bool _isAutoArchiveDaysCommitting;
    private bool _isRefreshingLeadSettings;

    public SettingsPage(
        StylePresetService stylePresets,
        ClientDatabaseService clientDb,
        string username)
    {
        _stylePresets = stylePresets;
        _clientDb = clientDb;
        _username = username;
        _syncButton = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
        _syncButton.Clicked += async (_, _) =>
        {
            var services = MauiProgram.AppServices!;
            await Navigation.PushAsync(new SyncSettingsPage(
                (SyncService)services.GetService(typeof(SyncService))!,
                (SyncConfigurationService)services.GetService(typeof(SyncConfigurationService))!,
                (DatabaseService)services.GetService(typeof(DatabaseService))!));
        };
        BackgroundColor = Color.FromArgb("#1A1A2E");

        var calendarExpiryPreference = CalendarLeadExpiryService.GetPreference();
        var autoArchivePreference = LeadAutoArchiveService.GetPreference();

        _leadsHeading = new Label
        {
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };

        _calendarExpiryLabel = new Label
        {
            FontSize = 14,
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        };

        _calendarExpiryStatusLabel = new Label
        {
            FontSize = 12,
            TextColor = Color.FromArgb("#AAAAAA"),
            VerticalTextAlignment = TextAlignment.Center
        };

        _calendarExpiryDaysEntry = AppLayout.KeepLeftToRight(new Entry
        {
            Text = calendarExpiryPreference.Days.ToString(),
            Keyboard = Keyboard.Numeric,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            HorizontalTextAlignment = TextAlignment.End,
            WidthRequest = 90,
            IsEnabled = calendarExpiryPreference.ExpireOverdueLeads
        });
        _calendarExpiryDaysEntry.Completed += OnCalendarExpiryDaysCommitted;
        _calendarExpiryDaysEntry.Unfocused += OnCalendarExpiryDaysCommitted;

        _calendarExpirySwitch = new Switch
        {
            IsToggled = calendarExpiryPreference.ExpireOverdueLeads,
            VerticalOptions = LayoutOptions.Center
        };
        _calendarExpirySwitch.Toggled += OnCalendarExpiryToggled;

        var calendarExpiryHeader = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        calendarExpiryHeader.Add(_calendarExpiryLabel, 0, 0);
        calendarExpiryHeader.Add(_calendarExpirySwitch, 1, 0);

        var calendarExpirySection = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    calendarExpiryHeader,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        HorizontalOptions = LayoutOptions.End,
                        Children =
                        {
                            _calendarExpiryStatusLabel,
                            _calendarExpiryDaysEntry
                        }
                    }
                }
            }
        };

        _autoArchiveDaysLabel = new Label
        {
            TextColor = Colors.White,
            FontSize = 14,
            VerticalTextAlignment = TextAlignment.Center
        };
        _autoArchiveDaysEntry = AppLayout.KeepLeftToRight(new Entry
        {
            Text = autoArchivePreference.DefaultDays.ToString(),
            Keyboard = Keyboard.Numeric,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            WidthRequest = 90
        });
        _autoArchiveDaysEntry.Completed += OnAutoArchiveDaysCommitted;
        _autoArchiveDaysEntry.Unfocused += OnAutoArchiveDaysCommitted;
        _autoArchiveNewLeadsLabel = new Label
        {
            TextColor = Colors.White,
            FontSize = 14,
            VerticalTextAlignment = TextAlignment.Center
        };
        _autoArchiveNewLeadsSwitch = new Switch
        {
            IsToggled = autoArchivePreference.EnabledForNewLeads
        };
        _autoArchiveNewLeadsSwitch.Toggled += async (_, e) =>
        {
            if (!_isRefreshingLeadSettings)
                await LeadAutoArchiveService.SetEnabledForNewLeadsAsync(e.Value);
        };
        _applyAutoArchiveButton = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8
        };
        _applyAutoArchiveButton.Clicked += async (_, _) => await ApplyAutoArchiveToAllAsync();
        var autoArchiveSection = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    CreateAutoArchiveSettingRow(_autoArchiveDaysLabel, _autoArchiveDaysEntry),
                    CreateAutoArchiveSettingRow(_autoArchiveNewLeadsLabel, _autoArchiveNewLeadsSwitch),
                    _applyAutoArchiveButton
                }
            }
        };

        _stylePresetsHeading = new Label
        {
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };
        _addStylePresetButton = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8
        };
        _addStylePresetButton.Clicked += async (_, _) => await AddPresetAsync();
        _stylePresetList = new VerticalStackLayout { Spacing = 10 };

        _toolbarHeading = CreateSectionHeading();
        _toolbarList = new VerticalStackLayout { Spacing = 8 };
        _resetToolbarButton = new Button
        {
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HorizontalOptions = LayoutOptions.Start
        };
        _resetToolbarButton.Clicked += async (_, _) =>
        {
            _resetToolbarButton.IsEnabled = false;
            try
            {
                await AppToolbarConfiguration.ResetAsync(_clientDb, _username);
                await LoadToolbarItemsAsync();
            }
            finally { _resetToolbarButton.IsEnabled = true; }
            RenderToolbarOptions();
        };

        _categoriesHeading = CreateSectionHeading();
        _addCategoryButton = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HorizontalOptions = LayoutOptions.Start
        };
        _addCategoryButton.Clicked += async (_, _) => await AddCategoryAsync();
        _categoryList = new VerticalStackLayout { Spacing = 8 };

        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(30),
                Spacing = 16,
                Children =
                {
                    _leadsHeading,
                    _syncButton,
                    calendarExpirySection,
                    autoArchiveSection,
                    _toolbarHeading,
                    _toolbarList,
                    _resetToolbarButton,
                    _categoriesHeading,
                    _addCategoryButton,
                    _categoryList,
                    _stylePresetsHeading,
                    _addStylePresetButton,
                    _stylePresetList
                }
            }
        };

        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        RefreshLeadSettings();
        await LoadToolbarItemsAsync();
        await LoadPresetsAsync();
        await LoadCategoriesAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        RefreshLeadSettings();
        await LoadToolbarItemsAsync();
        await LoadPresetsAsync();
        await LoadCategoriesAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SettingsTitle;
        _syncButton.Text = AppStrings.SyncTitle;
        _leadsHeading.Text = AppStrings.LeadsSettingsHeading;
        _calendarExpiryLabel.Text = AppStrings.ExpireOverdueCalendarLeads;
        _autoArchiveDaysLabel.Text = AppStrings.AutoArchiveDefaultDays;
        _autoArchiveNewLeadsLabel.Text = AppStrings.AutoArchiveNewLeads;
        _applyAutoArchiveButton.Text = AppStrings.ApplyAutoArchiveToAllActive;
        _stylePresetsHeading.Text = AppStrings.StylePresetsHeading;
        _addStylePresetButton.Text = AppStrings.AddStylePreset;
        _toolbarHeading.Text = AppStrings.ToolbarSettingsHeading;
        _resetToolbarButton.Text = AppStrings.ResetToDefault;
        _categoriesHeading.Text = AppStrings.CategoriesSettingsHeading;
        _addCategoryButton.Text = AppStrings.AddCategory;
        UpdateCalendarExpiryStatus();
        RenderToolbarOptions();
        RenderCategories();
        RenderPresets();
    }

    private void RenderToolbarOptions()
    {
        _toolbarList.Children.Clear();
        foreach (var item in _toolbarItems.OrderBy(i => i.ToolbarOrder))
        {
            var toolbarCheck = new CheckBox
            {
                IsChecked = item.IsVisible,
                IsEnabled = item.Code != AppToolbarConfiguration.HomeCode
            };
            var homeCheck = new CheckBox { IsChecked = item.IsVisibleOnHome };
            toolbarCheck.CheckedChanged += async (_, e) =>
                await ChangeDestinationAsync(item.Code, toolbarVisible: e.Value);
            homeCheck.CheckedChanged += async (_, e) =>
                await ChangeDestinationAsync(item.Code, homeVisible: e.Value);
            var toolbarUp = CreatePresetActionButton(AppStrings.MoveUp);
            var toolbarDown = CreatePresetActionButton(AppStrings.MoveDown);
            var homeUp = CreatePresetActionButton(AppStrings.MoveUp);
            var homeDown = CreatePresetActionButton(AppStrings.MoveDown);
            toolbarUp.IsEnabled = toolbarDown.IsEnabled =
                item.Code != AppToolbarConfiguration.HomeCode;
            toolbarUp.Clicked += async (_, _) => await MoveDestinationAsync(item.Code, false, -1);
            toolbarDown.Clicked += async (_, _) => await MoveDestinationAsync(item.Code, false, 1);
            homeUp.Clicked += async (_, _) => await MoveDestinationAsync(item.Code, true, -1);
            homeDown.Clicked += async (_, _) => await MoveDestinationAsync(item.Code, true, 1);
            _toolbarList.Children.Add(new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    new Label { Text = AppStrings.ToolbarDestination(item.Code),
                        FontAttributes = FontAttributes.Bold, TextColor = Colors.White },
                    new VerticalStackLayout { Spacing = 2, Children =
                    {
                        new HorizontalStackLayout { Spacing = 5, Children =
                        {
                            toolbarCheck,
                            new Label { Text = AppStrings.ShowInToolbar, TextColor = Colors.White,
                                VerticalTextAlignment = TextAlignment.Center }
                        }},
                        new HorizontalStackLayout { Spacing = 5, Children = { toolbarUp, toolbarDown } }
                    }},
                    new VerticalStackLayout { Spacing = 2, Children =
                    {
                        new HorizontalStackLayout { Spacing = 5, Children =
                        {
                            homeCheck,
                            new Label { Text = AppStrings.ShowOnHome, TextColor = Colors.White,
                                VerticalTextAlignment = TextAlignment.Center }
                        }},
                        new HorizontalStackLayout { Spacing = 5, Children = { homeUp, homeDown } }
                    }}
                }
            });
        }
    }

    private async Task LoadToolbarItemsAsync()
    {
        _toolbarItems = (await AppToolbarConfiguration.GetItemsAsync(_clientDb, _username)).ToList();
        RenderToolbarOptions();
    }

    private async Task ChangeDestinationAsync(string code,
        bool? toolbarVisible = null, bool? homeVisible = null)
    {
        int index = _toolbarItems.FindIndex(item => item.Code == code);
        if (index < 0) return;
        var previous = _toolbarItems[index];
        _toolbarItems[index] = previous with
        {
            IsVisible = toolbarVisible ?? previous.IsVisible,
            IsVisibleOnHome = homeVisible ?? previous.IsVisibleOnHome
        };
        try { await AppToolbarConfiguration.SaveAsync(_clientDb, _username, _toolbarItems); }
        catch (InvalidOperationException exception)
        {
            _toolbarItems[index] = previous;
            await DisplayAlert(AppStrings.ToolbarSettingsHeading, exception.Message, AppStrings.Ok);
        }
        RenderToolbarOptions();
    }

    private async Task MoveDestinationAsync(string code, bool onHome, int direction)
    {
        var sorted = (onHome
            ? _toolbarItems.OrderBy(item => item.HomeOrder)
            : _toolbarItems.OrderBy(item => item.ToolbarOrder)).ToList();
        int index = sorted.FindIndex(item => item.Code == code);
        int target = index + direction;
        if (index < 0 || target < 0 || target >= sorted.Count) return;
        if (!onHome && (sorted[target].Code == AppToolbarConfiguration.HomeCode ||
                        code == AppToolbarConfiguration.HomeCode)) return;
        (sorted[index], sorted[target]) = (sorted[target], sorted[index]);
        for (int position = 0; position < sorted.Count; position++)
        {
            var updated = onHome
                ? sorted[position] with { HomeOrder = position }
                : sorted[position] with { ToolbarOrder = position };
            int oldIndex = _toolbarItems.FindIndex(item => item.Code == updated.Code);
            _toolbarItems[oldIndex] = updated;
        }
        await AppToolbarConfiguration.SaveAsync(_clientDb, _username, _toolbarItems);
        RenderToolbarOptions();
    }
    private async Task LoadCategoriesAsync()
    {
        _categories = await _clientDb.GetCategoriesAsync(_username);
        RenderCategories();
    }

    private void RenderCategories()
    {
        _categoryList.Children.Clear();
        if (_categories.Count == 0)
        {
            _categoryList.Children.Add(new Label
            {
                Text = AppStrings.NoCategories,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var category in _categories)
        {
            var renameButton = CreatePresetActionButton(AppStrings.Rename);
            renameButton.Clicked += async (_, _) => await RenameCategoryAsync(category);
            var deleteButton = CreatePresetActionButton(AppStrings.Delete);
            deleteButton.Clicked += async (_, _) => await DeleteCategoryAsync(category);

            var row = new Grid
            {
                ColumnSpacing = 8,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(new Label
            {
                Text = category.Name,
                TextColor = Colors.White,
                VerticalTextAlignment = TextAlignment.Center
            }, 0, 0);
            row.Add(new HorizontalStackLayout
            {
                Spacing = 4,
                Children = { renameButton, deleteButton }
            }, 1, 0);
            _categoryList.Children.Add(row);
        }
    }

    private async Task AddCategoryAsync()
    {
        if (_isCategoryActionRunning) return;
        _isCategoryActionRunning = true;
        try
        {
            var created = await CategoryCreationFlow.RunAsync(
                this, _clientDb, _username);
            if (created != null)
                await LoadCategoriesAsync();
        }
        finally
        {
            _isCategoryActionRunning = false;
        }
    }

    private async Task RenameCategoryAsync(ClientCategory category)
    {
        if (_isCategoryActionRunning) return;
        _isCategoryActionRunning = true;
        try
        {
            string? name = await DisplayPromptAsync(
                AppStrings.RenameCategory,
                AppStrings.CategoryName,
                AppStrings.Save,
                AppStrings.Cancel,
                initialValue: category.Name);
            if (name == null || string.IsNullOrWhiteSpace(name)) return;

            await _clientDb.RenameCategoryAsync(category.Id, _username, name);
            await LoadCategoriesAsync();
        }
        finally
        {
            _isCategoryActionRunning = false;
        }
    }

    private async Task DeleteCategoryAsync(ClientCategory category)
    {
        if (_isCategoryActionRunning) return;
        _isCategoryActionRunning = true;
        try
        {
            var usage = await _clientDb.GetCategoryUsageCountsAsync(
                category.Id, _username);
            bool delete = await DisplayAlert(
                AppStrings.DeleteCategoryTitle,
                AppStrings.DeleteCategoryMessage(
                    category.Name,
                    usage.LeadCount,
                    usage.ObjectionCallCount),
                AppStrings.Delete,
                AppStrings.Cancel);
            if (!delete) return;

            await _clientDb.DeleteCategoryAsync(category.Id, _username);
            await LoadCategoriesAsync();
        }
        finally
        {
            _isCategoryActionRunning = false;
        }
    }

    private async void OnCalendarExpiryToggled(object? sender, ToggledEventArgs e)
    {
        if (_isRefreshingLeadSettings) return;
        await CalendarLeadExpiryService.SetEnabledAsync(e.Value);
        _calendarExpiryDaysEntry.IsEnabled = e.Value;
        UpdateCalendarExpiryStatus();
    }

    private async void OnCalendarExpiryDaysCommitted(object? sender, EventArgs e)
    {
        if (_isRefreshingLeadSettings) return;
        int days = int.TryParse(_calendarExpiryDaysEntry.Text, out int parsedDays)
            ? Math.Clamp(parsedDays, 0, 36500)
            : CalendarLeadExpiryPreference.Default.Days;
        await CalendarLeadExpiryService.SetDaysAsync(days);
        _calendarExpiryDaysEntry.Text = days.ToString();
        UpdateCalendarExpiryStatus();
    }

    private void UpdateCalendarExpiryStatus()
    {
        var preference = CalendarLeadExpiryService.GetPreference();
        _calendarExpiryStatusLabel.Text = preference.ExpireOverdueLeads
            ? AppStrings.CalendarLeadExpiryOn(preference.Days)
            : AppStrings.CalendarLeadExpiryOff;
    }

    private async void OnAutoArchiveDaysCommitted(object? sender, EventArgs e)
    {
        if (_isRefreshingLeadSettings) return;
        if (_isAutoArchiveDaysCommitting) return;
        _isAutoArchiveDaysCommitting = true;
        try
        {
            if (!int.TryParse(_autoArchiveDaysEntry.Text, out int days) || days < 0)
            {
                _autoArchiveDaysEntry.Text = LeadAutoArchiveService.GetPreference().DefaultDays.ToString();
                await DisplayAlert(AppStrings.Error, AppStrings.AutoArchiveDaysError, AppStrings.Ok);
                return;
            }
            await LeadAutoArchiveService.SetDefaultDaysAsync(days);
            _autoArchiveDaysEntry.Text = days.ToString();
        }
        finally
        {
            _isAutoArchiveDaysCommitting = false;
        }
    }

    private void RefreshLeadSettings()
    {
        _isRefreshingLeadSettings = true;
        try
        {
            var expiry = CalendarLeadExpiryService.GetPreference();
            var archive = LeadAutoArchiveService.GetPreference();
            _calendarExpirySwitch.IsToggled = expiry.ExpireOverdueLeads;
            _calendarExpiryDaysEntry.Text = expiry.Days.ToString();
            _calendarExpiryDaysEntry.IsEnabled = expiry.ExpireOverdueLeads;
            _autoArchiveNewLeadsSwitch.IsToggled = archive.EnabledForNewLeads;
            _autoArchiveDaysEntry.Text = archive.DefaultDays.ToString();
            UpdateCalendarExpiryStatus();
        }
        finally { _isRefreshingLeadSettings = false; }
    }

    private static Grid CreateAutoArchiveSettingRow(View label, View control)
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
        row.Add(label, 0, 0);
        row.Add(control, 1, 0);
        return row;
    }

    private async Task ApplyAutoArchiveToAllAsync()
    {
        if (_isApplyingAutoArchive) return;
        _isApplyingAutoArchive = true;
        _applyAutoArchiveButton.IsEnabled = false;
        try
        {
            var counts = await _clientDb.GetAutoArchiveApplyCountsAsync(_username);
            bool confirmed = await DisplayAlert(
                AppStrings.ApplyAutoArchiveToAllActive,
                AppStrings.ApplyAutoArchiveMessage(counts.ActiveCount, counts.WouldArchive),
                AppStrings.Confirm,
                AppStrings.Cancel);
            if (!confirmed) return;
            await _clientDb.EnableAutoArchiveForAllActiveAsync(_username);
            await AutoArchiveReviewFlow.TryOpenAsync(this, _clientDb, _username, manual: true);
        }
        finally
        {
            _applyAutoArchiveButton.IsEnabled = true;
            _isApplyingAutoArchive = false;
        }
    }

    private async Task LoadPresetsAsync()
    {
        _presets = await _stylePresets.GetPresetsAsync(_username);
        RenderPresets();
    }

    private void RenderPresets()
    {
        _stylePresetList.Children.Clear();
        if (_presets.Count == 0)
        {
            _stylePresetList.Children.Add(new Label
            {
                Text = AppStrings.NoStylePresets,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var preset in _presets)
            _stylePresetList.Children.Add(CreatePresetCard(preset));
    }

    private Frame CreatePresetCard(StylePreset preset)
    {
        var previewLabel = new Label
        {
            Text = preset.Name,
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.WordWrap
        };
        var editButton = CreatePresetActionButton(AppStrings.Edit);
        editButton.Clicked += async (_, _) => await EditPresetAsync(preset);
        var deleteButton = CreatePresetActionButton(AppStrings.Delete);
        deleteButton.Clicked += async (_, _) => await DeletePresetAsync(preset);
        var upButton = CreatePresetActionButton(AppStrings.MoveUp);
        upButton.Clicked += async (_, _) =>
        {
            await _stylePresets.MovePresetAsync(preset.Id, _username, -1);
            await LoadPresetsAsync();
        };
        var downButton = CreatePresetActionButton(AppStrings.MoveDown);
        downButton.Clicked += async (_, _) =>
        {
            await _stylePresets.MovePresetAsync(preset.Id, _username, 1);
            await LoadPresetsAsync();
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
        row.Add(previewLabel, 0, 0);
        row.Add(new HorizontalStackLayout
        {
            Spacing = 4,
            Children = { upButton, downButton, editButton, deleteButton }
        }, 1, 0);

        var card = new Frame
        {
            BorderColor = Color.FromArgb("#707070"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = row
        };
        StyleColorHelper.Apply(
            card,
            [previewLabel],
            new ResolvedStyleColors(preset.FillColor, preset.FontColor),
            Color.FromArgb("#2A2A3E"),
            Colors.White);
        return card;
    }

    private async Task AddPresetAsync()
    {
        string? name = await DisplayPromptAsync(
            AppStrings.AddStylePreset,
            AppStrings.PresetName,
            AppStrings.Confirm,
            AppStrings.Cancel);
        if (name == null) return;

        var colorPage = new ColorSelectionPage("#2A2A3E", "#FFFFFF", allowSaveAsPreset: false);
        await Navigation.PushAsync(colorPage);
        var colors = await colorPage.GetResultAsync();
        if (colors == null) return;

        await _stylePresets.AddPresetAsync(
            _username, name, colors.FillColor, colors.FontColor);
        await LoadPresetsAsync();
    }

    private async Task EditPresetAsync(StylePreset preset)
    {
        string? name = await DisplayPromptAsync(
            AppStrings.EditStylePreset,
            AppStrings.PresetName,
            AppStrings.Confirm,
            AppStrings.Cancel,
            initialValue: preset.Name);
        if (name == null) return;

        var colorPage = new ColorSelectionPage(
            preset.FillColor, preset.FontColor, allowSaveAsPreset: false);
        await Navigation.PushAsync(colorPage);
        var colors = await colorPage.GetResultAsync();
        if (colors == null) return;

        preset.Name = name;
        preset.FillColor = colors.FillColor;
        preset.FontColor = colors.FontColor;
        await _stylePresets.UpdatePresetAsync(preset, _username);
        await LoadPresetsAsync();
    }

    private async Task DeletePresetAsync(StylePreset preset)
    {
        int usageCount = await _stylePresets.GetUsageCountAsync(preset.Id, _username);
        bool delete = await DisplayAlert(
            AppStrings.DeleteStylePresetTitle,
            AppStrings.DeleteStylePresetMessage(preset.Name, usageCount),
            AppStrings.Delete,
            AppStrings.Cancel);
        if (!delete) return;

        await _stylePresets.DeletePresetAsync(preset.Id, _username);
        await LoadPresetsAsync();
    }

    private static Button CreatePresetActionButton(string text) => new()
    {
        Text = text,
        FontSize = 11,
        HeightRequest = 32,
        Padding = new Thickness(8, 0),
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 6
    };

    private static Label CreateSectionHeading() => new()
    {
        FontSize = 22,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White
    };
}
