using Microsoft.Maui.Layouts;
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
    private readonly Label _askChecklistPointsLabel;
    private readonly Switch _askChecklistPointsSwitch;
    private readonly Label _calendarDefaultTabLabel;
    private readonly Picker _calendarDefaultTabPicker;
    private readonly Label _calendarChipLimitLabel;
    private readonly Picker _calendarChipLimitPicker;
    private readonly Button _applyAutoArchiveButton;
    private readonly Label _stylePresetsHeading;
    private readonly Button _addStylePresetButton;
    private readonly VerticalStackLayout _stylePresetList;
    private readonly LeadLabelService _labels;
    private readonly Label _labelsHeading;
    private readonly Button _addLabelButton;
    private readonly VerticalStackLayout _labelList;
    private List<LeadColorLabel> _leadLabels = new();
    private readonly SalesService _sales;
    private readonly Label _saleTypesHeading;
    private readonly Button _addSaleTypeButton;
    private readonly VerticalStackLayout _saleTypesList;
    private readonly Label _conductsHeading;
    private readonly Button _addConductButton;
    private readonly VerticalStackLayout _conductsList;
    private List<SaleType> _saleTypes = new();
    private List<SaleConduct> _saleConducts = new();
    private readonly Label _toolbarHeading;
    private readonly Label _buttonsDescription;
    private readonly Button _toolbarTab;
    private readonly Button _homeTab;
    private readonly VerticalStackLayout _homeSortRow;
    private readonly Label _homeSortLabel;
    private readonly Picker _homeSortPicker;
    private readonly VerticalStackLayout _toolbarList;
    private readonly Button _resetToolbarButton;
    private readonly Label _diagnosticsHeading;
    private readonly Button _copyLogButton;
    private readonly Button _clearLogButton;
    private readonly Label _categoriesHeading;
    private readonly Button _addCategoryButton;
    private readonly VerticalStackLayout _categoryList;
    private List<StylePreset> _presets = new();
    private List<AppToolbarItem> _toolbarItems = new();
    private HashSet<string> _pinnedHomeCodes = new(StringComparer.Ordinal);
    private bool _showHomeButtons;
    private string _homeSortMode = HomeSortModes.Az;
    private bool _isUpdatingHomeSortPicker;
    private bool _isChangingButtons;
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
        _labels = new LeadLabelService(clientDb);
        _sales = new SalesService(clientDb);
        _username = username;
        _syncButton = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
        _syncButton.Clicked += async (_, _) =>
        {
            var services = MauiProgram.AppServices!;
            await DiagnosticNavigation.PushAsync(Navigation, new SyncSettingsPage(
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

        _askChecklistPointsLabel = new Label
        {
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            VerticalTextAlignment = TextAlignment.Center
        };
        _askChecklistPointsSwitch = new Switch
        {
            IsToggled = LeadSetupSettingsService.Current.AskPointsWhenCreatingChecklistItems,
            VerticalOptions = LayoutOptions.Center
        };
        _askChecklistPointsSwitch.Toggled += async (_, e) =>
        {
            if (!_isRefreshingLeadSettings)
                await LeadSetupSettingsService.SaveFieldAsync(
                    nameof(LeadSetupSettings.AskPointsWhenCreatingChecklistItems), e.Value);
        };
        var checklistPointsSection = new Frame
        {
            Style = (Style)Application.Current.Resources["PointBreakdownPanelStyle"],
            Content = CreateAutoArchiveSettingRow(
                _askChecklistPointsLabel, _askChecklistPointsSwitch)
        };
        _calendarDefaultTabLabel = new Label
        {
            Style = (Style)Application.Current.Resources["PointBreakdownNameStyle"],
            VerticalTextAlignment = TextAlignment.Center
        };
        _calendarDefaultTabPicker = new Picker
        {
            Style = (Style)Application.Current.Resources["StatsRangePickerStyle"],
            WidthRequest = 190
        };
        _calendarDefaultTabPicker.SelectedIndexChanged += async (_, _) =>
        {
            if (_isRefreshingLeadSettings || _calendarDefaultTabPicker.SelectedIndex < 0) return;
            await LeadSetupSettingsService.SaveFieldAsync(
                nameof(LeadSetupSettings.CalendarDefaultTab),
                _calendarDefaultTabPicker.SelectedIndex == 0
                    ? CalendarDefaultTabs.Leads : CalendarDefaultTabs.SalesNotConnected);
        };
        var calendarTabSection = new Frame
        {
            Style = (Style)Application.Current.Resources["PointBreakdownPanelStyle"],
            Content = CreateAutoArchiveSettingRow(
                _calendarDefaultTabLabel, _calendarDefaultTabPicker)
        };
        _calendarChipLimitLabel = new Label
        {
            Style = (Style)Application.Current.Resources["PointBreakdownNameStyle"],
            VerticalTextAlignment = TextAlignment.Center
        };
        _calendarChipLimitPicker = new Picker
        {
            Style = (Style)Application.Current.Resources["StatsRangePickerStyle"],
            WidthRequest = 80
        };
        foreach (int value in Enumerable.Range(CalendarDayChipLimit.Minimum,
            CalendarDayChipLimit.Maximum - CalendarDayChipLimit.Minimum + 1))
            _calendarChipLimitPicker.Items.Add(AppLayout.FixedText(value));
        _calendarChipLimitPicker.SelectedIndexChanged += async (_, _) =>
        {
            if (_isRefreshingLeadSettings || _calendarChipLimitPicker.SelectedIndex < 0) return;
            await LeadSetupSettingsService.SaveFieldAsync(
                nameof(LeadSetupSettings.CalendarDayChipLimit),
                _calendarChipLimitPicker.SelectedIndex + CalendarDayChipLimit.Minimum);
        };
        var calendarChipLimitSection = new Frame
        {
            Style = (Style)Application.Current.Resources["PointBreakdownPanelStyle"],
            Content = CreateAutoArchiveSettingRow(
                _calendarChipLimitLabel, _calendarChipLimitPicker)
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
        _labelsHeading = CreateSectionHeading();
        _addLabelButton = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
        _addLabelButton.Clicked += async (_, _) => await AddLabelAsync();
        _labelList = new VerticalStackLayout { Spacing = 10 };
        _saleTypesHeading = CreateSectionHeading();
        _addSaleTypeButton = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
        _addSaleTypeButton.Clicked += async (_, _) => await AddSaleItemAsync(false);
        _saleTypesList = new VerticalStackLayout { Spacing = 10 };
        _conductsHeading = CreateSectionHeading();
        _addConductButton = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
        _addConductButton.Clicked += async (_, _) => await AddSaleItemAsync(true);
        _conductsList = new VerticalStackLayout { Spacing = 10 };

        _toolbarHeading = CreateSectionHeading();
        _buttonsDescription = new Label
        {
            FontSize = 13,
            TextColor = Color.FromArgb("#BBBBCC"),
            LineBreakMode = LineBreakMode.WordWrap
        };
        _toolbarTab = CreateButtonPlaceTab();
        _homeTab = CreateButtonPlaceTab();
        _toolbarTab.Clicked += (_, _) =>
        {
            _showHomeButtons = false;
            RenderToolbarOptions();
        };
        _homeTab.Clicked += (_, _) =>
        {
            _showHomeButtons = true;
            RenderToolbarOptions();
        };
        var buttonPlaceTabs = new Grid
        {
            ColumnSpacing = 6,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        buttonPlaceTabs.Add(_toolbarTab, 0, 0);
        buttonPlaceTabs.Add(_homeTab, 1, 0);
        _homeSortLabel = new Label { TextColor = Colors.White };
        _homeSortPicker = new Picker
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            TitleColor = Color.FromArgb("#AAAAAA")
        };
        _homeSortPicker.SelectedIndexChanged += async (_, _) => await ChangeHomeSortAsync();
        _homeSortRow = new VerticalStackLayout { Spacing = 4,
            Children = { _homeSortLabel, _homeSortPicker } };
        _toolbarList = new VerticalStackLayout { Spacing = 4 };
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

        _diagnosticsHeading = CreateSectionHeading();
        _copyLogButton = CreatePresetActionButton("");
        _clearLogButton = CreatePresetActionButton("");
        _copyLogButton.Clicked += async (_, _) =>
        {
            _copyLogButton.IsEnabled = false;
            try
            {
                await Clipboard.Default.SetTextAsync(DiagnosticLog.ReadAll());
                await DisplayAlert(AppStrings.DiagnosticsHeading,
                    AppStrings.DiagnosticsCopied, AppStrings.Ok);
            }
            catch (Exception)
            {
                await DisplayAlert(AppStrings.DiagnosticsHeading,
                    AppStrings.DiagnosticsCopyFailed, AppStrings.Ok);
            }
            finally { _copyLogButton.IsEnabled = true; }
        };
        _clearLogButton.Clicked += async (_, _) =>
        {
            _clearLogButton.IsEnabled = false;
            try
            {
                bool cleared = DiagnosticLog.Clear();
                await DisplayAlert(AppStrings.DiagnosticsHeading,
                    cleared ? AppStrings.DiagnosticsCleared : AppStrings.DiagnosticsClearFailed,
                    AppStrings.Ok);
            }
            finally { _clearLogButton.IsEnabled = true; }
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
                    checklistPointsSection,
                    calendarTabSection,
                    calendarChipLimitSection,
                    _toolbarHeading,
                    _buttonsDescription,
                    buttonPlaceTabs,
                    _homeSortRow,
                    _toolbarList,
                    _resetToolbarButton,
                    _diagnosticsHeading,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { _copyLogButton, _clearLogButton }
                    },
                    _categoriesHeading,
                    _addCategoryButton,
                    _categoryList,
                    _stylePresetsHeading,
                    _addStylePresetButton,
                    _stylePresetList,
                    _labelsHeading,
                    _addLabelButton,
                    _labelList,
                    _saleTypesHeading,
                    _addSaleTypeButton,
                    _saleTypesList,
                    _conductsHeading,
                    _addConductButton,
                    _conductsList
                }
            }
        };

        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        RefreshLeadSettings();
        await LoadToolbarItemsAsync();
        await LoadPresetsAsync();
        await LoadCategoriesAsync();
        await LoadLabelsAsync();
        await LoadSalesSetupAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        RefreshLeadSettings();
        await LoadToolbarItemsAsync();
        await LoadPresetsAsync();
        await LoadCategoriesAsync();
        await LoadLabelsAsync();
        await LoadSalesSetupAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SettingsTitle;
        _syncButton.Text = AppStrings.SyncTitle;
        _leadsHeading.Text = AppStrings.LeadsSettingsHeading;
        _calendarExpiryLabel.Text = AppStrings.ExpireOverdueCalendarLeads;
        _autoArchiveDaysLabel.Text = AppStrings.AutoArchiveDefaultDays;
        _autoArchiveNewLeadsLabel.Text = AppStrings.AutoArchiveNewLeads;
        _askChecklistPointsLabel.Text = AppStrings.AskChecklistItemPointsSetting;
        _calendarDefaultTabLabel.Text = AppStrings.CalendarOpensOn;
        _calendarChipLimitLabel.Text = AppStrings.CalendarDayChipLimitSetting;
        bool wasRefreshingLeadSettings = _isRefreshingLeadSettings;
        _isRefreshingLeadSettings = true;
        _calendarDefaultTabPicker.Items.Clear();
        _calendarDefaultTabPicker.Items.Add(AppStrings.CalendarLeadsTab);
        _calendarDefaultTabPicker.Items.Add(AppStrings.CalendarSalesNotConnected);
        _calendarDefaultTabPicker.SelectedIndex =
            LeadSetupSettingsService.Current.CalendarDefaultTab ==
            CalendarDefaultTabs.SalesNotConnected ? 1 : 0;
        _calendarChipLimitPicker.SelectedIndex = Math.Clamp(
            LeadSetupSettingsService.Current.CalendarDayChipLimit,
            CalendarDayChipLimit.Minimum, CalendarDayChipLimit.Maximum) -
            CalendarDayChipLimit.Minimum;
        _isRefreshingLeadSettings = wasRefreshingLeadSettings;
        _applyAutoArchiveButton.Text = AppStrings.ApplyAutoArchiveToAllActive;
        _stylePresetsHeading.Text = AppStrings.StylePresetsHeading;
        _addStylePresetButton.Text = AppStrings.AddStylePreset;
        _labelsHeading.Text = AppStrings.LabelsHeading;
        _addLabelButton.Text = AppStrings.AddLabel;
        _saleTypesHeading.Text = AppStrings.SaleTypesHeading;
        _addSaleTypeButton.Text = AppStrings.NewSaleType;
        _conductsHeading.Text = AppStrings.ConductsHeading;
        _addConductButton.Text = AppStrings.NewConduct;
        RenderSalesSetup();
        _toolbarHeading.Text = AppStrings.ButtonsSettingsHeading;
        _buttonsDescription.Text = AppStrings.ButtonsSettingsDescription;
        _resetToolbarButton.Text = AppStrings.ResetToDefault;
        _diagnosticsHeading.Text = AppStrings.DiagnosticsHeading;
        _copyLogButton.Text = AppStrings.DiagnosticsCopyLog;
        _clearLogButton.Text = AppStrings.DiagnosticsClearLog;
        _categoriesHeading.Text = AppStrings.CategoriesSettingsHeading;
        _addCategoryButton.Text = AppStrings.AddCategory;
        UpdateCalendarExpiryStatus();
        RenderToolbarOptions();
        RenderCategories();
        RenderPresets();
        RenderLabels();
    }

    private void RenderToolbarOptions()
    {
        _toolbarTab.Text = AppStrings.ToolbarSettingsHeading;
        _homeTab.Text = AppStrings.HomeTitle;
        _toolbarTab.BackgroundColor = Color.FromArgb(_showHomeButtons ? "#424252" : "#1565C0");
        _homeTab.BackgroundColor = Color.FromArgb(_showHomeButtons ? "#1565C0" : "#424252");
        _homeSortRow.IsVisible = _showHomeButtons;
        _homeSortLabel.Text = AppStrings.HomeSortLabel;
        _isUpdatingHomeSortPicker = true;
        _homeSortPicker.Items.Clear();
        _homeSortPicker.Items.Add(AppStrings.HomeSortManual);
        _homeSortPicker.Items.Add(AppStrings.HomeSortAz);
        _homeSortPicker.Items.Add(AppStrings.HomeSortZa);
        _homeSortPicker.SelectedIndex = Array.IndexOf(HomeSortModes.All, _homeSortMode);
        _homeSortPicker.IsEnabled = !_isChangingButtons;
        _isUpdatingHomeSortPicker = false;
        _toolbarList.Children.Clear();
        var sorted = _showHomeButtons
            ? AppToolbarConfiguration.OrderHomeItems(_toolbarItems.Where(item =>
                item.Code != AppToolbarConfiguration.HomeCode), _homeSortMode)
            : _toolbarItems.OrderBy(item => item.ToolbarOrder).ToList();
        var shown = sorted.Where(item => _showHomeButtons ? item.IsVisibleOnHome : item.IsVisible)
            .ToList();
        var hidden = sorted.Where(item => !(_showHomeButtons ? item.IsVisibleOnHome : item.IsVisible))
            .ToList();

        for (int index = 0; index < shown.Count; index++)
        {
            var item = shown[index];
            bool canMove = item.Code != AppToolbarConfiguration.HomeCode &&
                (!_showHomeButtons || _homeSortMode == HomeSortModes.Manual);
            _toolbarList.Children.Add(CreateDestinationRow(item, hidden: false,
                canMoveUp: canMove && index > 0 &&
                    shown[index - 1].Code != AppToolbarConfiguration.HomeCode,
                canMoveDown: canMove && index < shown.Count - 1));
        }

        if (hidden.Count == 0) return;
        _toolbarList.Children.Add(new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromArgb("#5B5B70"),
            Margin = new Thickness(0, 8, 0, 2)
        });
        _toolbarList.Children.Add(new Label
        {
            Text = AppStrings.HiddenButtonsHeading,
            FontSize = 13,
            TextColor = Color.FromArgb("#AAAAAA")
        });
        foreach (var item in hidden)
            _toolbarList.Children.Add(CreateDestinationRow(item, hidden: true,
                canMoveUp: false, canMoveDown: false));
    }

    private View CreateDestinationRow(AppToolbarItem item, bool hidden,
        bool canMoveUp, bool canMoveDown)
    {
        var checkbox = new CheckBox
        {
            IsChecked = !hidden,
            IsEnabled = item.Code != AppToolbarConfiguration.HomeCode && !_isChangingButtons,
            WidthRequest = 38,
            VerticalOptions = LayoutOptions.Center
        };
        checkbox.CheckedChanged += async (_, e) =>
            await ChangeDestinationAsync(item.Code, e.Value);

        var up = CreateDestinationArrowButton(AppStrings.MoveUp);
        var down = CreateDestinationArrowButton(AppStrings.MoveDown);
        up.IsEnabled = canMoveUp && !_isChangingButtons;
        down.IsEnabled = canMoveDown && !_isChangingButtons;
        up.IsVisible = down.IsVisible = !hidden &&
            (!_showHomeButtons || _homeSortMode == HomeSortModes.Manual);
        up.Clicked += async (_, _) => await MoveDestinationAsync(item.Code, -1);
        down.Clicked += async (_, _) => await MoveDestinationAsync(item.Code, 1);

        var pin = CreateDestinationArrowButton(_pinnedHomeCodes.Contains(item.Code)
            ? AppStrings.HomePinnedStar : AppStrings.HomeUnpinnedStar);
        pin.IsVisible = _showHomeButtons;
        pin.IsEnabled = _showHomeButtons && !hidden && !_isChangingButtons;
        SemanticProperties.SetDescription(pin, _pinnedHomeCodes.Contains(item.Code)
            ? AppStrings.UnpinFromQuickAccess : AppStrings.PinToQuickAccess);
        pin.Clicked += async (_, _) => await ChangeHomePinAsync(item.Code);

        var row = new Grid
        {
            ColumnSpacing = 4,
            MinimumHeightRequest = 42,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        row.Add(checkbox, 0, 0);
        row.Add(new Label
        {
            Text = _showHomeButtons ? AppStrings.HomeDestination(item.Code)
                : AppStrings.ToolbarDestination(item.Code),
            TextColor = Color.FromArgb(hidden ? "#9999AA" : "#FFFFFF"),
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1,
            VerticalTextAlignment = TextAlignment.Center
        }, 1, 0);
        row.Add(pin, 2, 0);
        row.Add(up, 3, 0);
        row.Add(down, 4, 0);
        return row;
    }

    private static Button CreateDestinationArrowButton(string text) => new()
    {
        Text = text,
        FontSize = 16,
        HeightRequest = 32,
        WidthRequest = 34,
        MinimumWidthRequest = 0,
        Padding = new Thickness(0),
        BackgroundColor = Color.FromArgb("#424252"),
        TextColor = Colors.White,
        CornerRadius = 6
    };

    private static Button CreateButtonPlaceTab() => new()
    {
        TextColor = Colors.White,
        CornerRadius = 7,
        HeightRequest = 38,
        Padding = new Thickness(8, 0)
    };

    private async Task LoadToolbarItemsAsync()
    {
        _toolbarItems = (await AppToolbarConfiguration.GetItemsAsync(_clientDb, _username)).ToList();
        _pinnedHomeCodes = await new HomeQuickAccessService(_clientDb).GetPinnedAsync(_username);
        _homeSortMode = AppToolbarConfiguration.HomeSortMode(_toolbarItems);
        RenderToolbarOptions();
    }

    private async Task ChangeHomePinAsync(string code)
    {
        if (_isChangingButtons || !_showHomeButtons) return;
        _isChangingButtons = true;
        try
        {
            await new HomeQuickAccessService(_clientDb).SetPinnedAsync(_username, code,
                !_pinnedHomeCodes.Contains(code));
            await LoadToolbarItemsAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlert(AppStrings.ButtonsSettingsHeading, exception.Message, AppStrings.Ok);
        }
        finally { _isChangingButtons = false; RenderToolbarOptions(); }
    }

    private async Task ChangeHomeSortAsync()
    {
        if (_isUpdatingHomeSortPicker || _isChangingButtons || !_showHomeButtons ||
            _homeSortPicker.SelectedIndex < 0) return;
        string mode = HomeSortModes.All[_homeSortPicker.SelectedIndex];
        if (mode == _homeSortMode) return;
        _isChangingButtons = true;
        _homeSortPicker.IsEnabled = false;
        try
        {
            await AppToolbarConfiguration.SaveHomeSortAsync(_clientDb, _username, mode);
            await LoadToolbarItemsAsync();
        }
        finally
        {
            _isChangingButtons = false;
            RenderToolbarOptions();
        }
    }

    private async Task ChangeDestinationAsync(string code, bool visible)
    {
        if (_isChangingButtons) return;
        int index = _toolbarItems.FindIndex(item => item.Code == code);
        if (index < 0) return;
        if (code == AppToolbarConfiguration.HomeCode && !_showHomeButtons)
            return;
        _isChangingButtons = true;
        var previous = _toolbarItems.ToList();
        var item = _toolbarItems[index];
        bool onHome = _showHomeButtons;
        var sorted = _toolbarItems
            .Where(row => !onHome || row.Code != AppToolbarConfiguration.HomeCode)
            .OrderBy(row => onHome ? row.HomeOrder : row.ToolbarOrder)
            .ToList();
        var shown = sorted.Where(row => onHome ? row.IsVisibleOnHome : row.IsVisible)
            .ToList();
        var hidden = sorted.Where(row => !(onHome ? row.IsVisibleOnHome : row.IsVisible))
            .ToList();
        shown.RemoveAll(row => row.Code == code);
        hidden.RemoveAll(row => row.Code == code);
        var updated = onHome
            ? item with { IsVisibleOnHome = visible }
            : item with { IsVisible = visible };
        if (onHome && _homeSortMode != HomeSortModes.Manual)
        {
            _toolbarItems[index] = updated;
            try
            {
                await AppToolbarConfiguration.SaveAsync(_clientDb, _username, _toolbarItems);
                if (!visible) _pinnedHomeCodes.Remove(code);
            }
            catch (InvalidOperationException exception)
            {
                _toolbarItems = previous;
                await DisplayAlert(AppStrings.ButtonsSettingsHeading, exception.Message, AppStrings.Ok);
            }
            finally { _isChangingButtons = false; }
            RenderToolbarOptions();
            return;
        }
        if (visible) shown.Add(updated);
        else hidden.Add(updated);
        ApplyDestinationOrder(shown.Concat(hidden), onHome);
        try
        {
            await AppToolbarConfiguration.SaveAsync(_clientDb, _username, _toolbarItems);
        }
        catch (InvalidOperationException exception)
        {
            _toolbarItems = previous;
            _isChangingButtons = false;
            RenderToolbarOptions();
            await DisplayAlert(AppStrings.ButtonsSettingsHeading, exception.Message, AppStrings.Ok);
            return;
        }
        finally { _isChangingButtons = false; }
        if (onHome && !visible) _pinnedHomeCodes.Remove(code);
        RenderToolbarOptions();
    }

    private void ApplyDestinationOrder(IEnumerable<AppToolbarItem> items, bool onHome)
    {
        int position = 0;
        foreach (var item in items)
        {
            var updated = onHome
                ? item with { HomeOrder = position++ }
                : item with { ToolbarOrder = item.Code == AppToolbarConfiguration.HomeCode
                    ? -1 : position++ };
            int oldIndex = _toolbarItems.FindIndex(row => row.Code == updated.Code);
            _toolbarItems[oldIndex] = updated;
        }
    }

    private async Task MoveDestinationAsync(string code, int direction)
    {
        if (_isChangingButtons) return;
        bool onHome = _showHomeButtons;
        if (onHome && _homeSortMode != HomeSortModes.Manual) return;
        var shown = _toolbarItems
            .Where(item => (onHome ? item.IsVisibleOnHome : item.IsVisible) &&
                (!onHome || item.Code != AppToolbarConfiguration.HomeCode))
            .OrderBy(item => onHome ? item.HomeOrder : item.ToolbarOrder)
            .ToList();
        int index = shown.FindIndex(item => item.Code == code);
        int target = index + direction;
        if (index < 0 || target < 0 || target >= shown.Count) return;
        if (!onHome && (shown[index].Code == AppToolbarConfiguration.HomeCode ||
                        shown[target].Code == AppToolbarConfiguration.HomeCode)) return;
        _isChangingButtons = true;
        (shown[index], shown[target]) = (shown[target], shown[index]);
        var hidden = _toolbarItems
            .Where(item => (!onHome || item.Code != AppToolbarConfiguration.HomeCode) &&
                !(onHome ? item.IsVisibleOnHome : item.IsVisible))
            .OrderBy(item => onHome ? item.HomeOrder : item.ToolbarOrder)
            .ToList();
        ApplyDestinationOrder(shown.Concat(hidden), onHome);
        try
        {
            await AppToolbarConfiguration.SaveAsync(_clientDb, _username, _toolbarItems);
        }
        finally { _isChangingButtons = false; }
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
            _askChecklistPointsSwitch.IsToggled =
                LeadSetupSettingsService.Current.AskPointsWhenCreatingChecklistItems;
            _calendarDefaultTabPicker.SelectedIndex =
                LeadSetupSettingsService.Current.CalendarDefaultTab ==
                CalendarDefaultTabs.SalesNotConnected ? 1 : 0;
            _calendarChipLimitPicker.SelectedIndex = Math.Clamp(
                LeadSetupSettingsService.Current.CalendarDayChipLimit,
                CalendarDayChipLimit.Minimum, CalendarDayChipLimit.Maximum) -
                CalendarDayChipLimit.Minimum;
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
        await DiagnosticNavigation.PushAsync(Navigation, colorPage);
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
        await DiagnosticNavigation.PushAsync(Navigation, colorPage);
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

    private async Task LoadLabelsAsync()
    {
        _leadLabels = await _labels.GetAsync(_username);
        RenderLabels();
    }

    private async Task LoadSalesSetupAsync()
    {
        _saleTypes = await _sales.GetTypesAsync(_username);
        _saleConducts = await _sales.GetConductsAsync(_username);
        RenderSalesSetup();
    }

    private void RenderSalesSetup()
    {
        _saleTypesList.Children.Clear();
        _conductsList.Children.Clear();
        foreach (var item in _saleTypes)
        {
            var up = CreatePresetActionButton(AppStrings.MoveUp);
            up.Clicked += async (_, _) => { await _sales.MoveTypeAsync(item, -1); await LoadSalesSetupAsync(); };
            var down = CreatePresetActionButton(AppStrings.MoveDown);
            down.Clicked += async (_, _) => { await _sales.MoveTypeAsync(item, 1); await LoadSalesSetupAsync(); };
            var rename = CreatePresetActionButton(AppStrings.Rename);
            rename.Clicked += async (_, _) =>
            {
                string? name = await DisplayPromptAsync(AppStrings.Rename, AppStrings.SaleTypeName,
                    AppStrings.Ok, AppStrings.Cancel, initialValue: item.Name);
                if (string.IsNullOrWhiteSpace(name)) return;
                await _sales.RenameTypeAsync(item, name.Trim());
                await LoadSalesSetupAsync();
            };
            var commission = CreatePresetActionButton(AppStrings.SaleTypeCommissionEdit);
            commission.Clicked += async (_, _) =>
            {
                if (await SaleTypeFlow.EditCommissionAsync(this, _sales, item))
                    await LoadSalesSetupAsync();
            };
            var delete = CreatePresetActionButton(AppStrings.Delete);
            delete.Clicked += async (_, _) =>
            {
                int count = await _sales.CountTypeAsync(item);
                if (!await DisplayAlert(AppStrings.Delete, AppStrings.DeleteSaleTypeMessage(item.Name, count),
                    AppStrings.Delete, AppStrings.Cancel)) return;
                await _sales.DeleteTypeAsync(item);
                await LoadSalesSetupAsync();
            };
            _saleTypesList.Children.Add(SaleSetupRow(item.Name,
                AppStrings.SaleTypeCommissionSummary(item.CommissionAmount, item.PaymentBasis),
                up, down, rename, commission, delete));
        }
        foreach (var item in _saleConducts)
        {
            var up = CreatePresetActionButton(AppStrings.MoveUp);
            up.Clicked += async (_, _) => { await _sales.MoveConductAsync(item, -1); await LoadSalesSetupAsync(); };
            var down = CreatePresetActionButton(AppStrings.MoveDown);
            down.Clicked += async (_, _) => { await _sales.MoveConductAsync(item, 1); await LoadSalesSetupAsync(); };
            var rename = CreatePresetActionButton(AppStrings.Rename);
            rename.Clicked += async (_, _) =>
            {
                string? name = await DisplayPromptAsync(AppStrings.Rename, AppStrings.ConductName,
                    AppStrings.Ok, AppStrings.Cancel, initialValue: item.Name);
                if (string.IsNullOrWhiteSpace(name)) return;
                await _sales.RenameConductAsync(item, name.Trim());
                await LoadSalesSetupAsync();
            };
            var delete = CreatePresetActionButton(AppStrings.Delete);
            delete.Clicked += async (_, _) =>
            {
                int count = await _sales.CountConductAsync(item);
                if (!await DisplayAlert(AppStrings.Delete, AppStrings.DeleteConductMessage(item.Name, count),
                    AppStrings.Delete, AppStrings.Cancel)) return;
                await _sales.DeleteConductAsync(item);
                await LoadSalesSetupAsync();
            };
            _conductsList.Children.Add(SaleSetupRow(item.Name, null, up, down, rename, delete));
        }
    }

    private static Frame SaleSetupRow(string name, string? detail, params Button[] actions)
    {
        var actionRow = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap };
        foreach (var action in actions) actionRow.Children.Add(action);
        return new Frame
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            Content = new VerticalStackLayout { Spacing = 6, Children =
            {
                new Label { Text = name, TextColor = Colors.White },
                new Label { Text = detail, IsVisible = detail != null,
                    Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] },
                actionRow
            } }
        };
    }

    private async Task AddSaleItemAsync(bool conduct)
    {
        if (conduct)
        {
            string? name = await DisplayPromptAsync(AppStrings.NewConduct, AppStrings.ConductName,
                AppStrings.Ok, AppStrings.Cancel);
            if (string.IsNullOrWhiteSpace(name)) return;
            await _sales.AddConductAsync(_username, name.Trim());
        }
        else if (await SaleTypeFlow.CreateAsync(this, _sales, _username) == null) return;
        await LoadSalesSetupAsync();
    }

    private void RenderLabels()
    {
        _labelList.Children.Clear();
        if (_leadLabels.Count == 0)
        {
            _labelList.Children.Add(new Label { Text = AppStrings.NoLabels, TextColor = Colors.White });
            return;
        }
        foreach (var label in _leadLabels)
        {
            var name = new Label { Text = label.Name, TextColor = Color.FromArgb(label.FontColor),
                BackgroundColor = Color.FromArgb(label.FillColor), FontSize = 16,
                Padding = new Thickness(8), FontAttributes = FontAttributes.Bold };
            var meaning = new Label { Text = label.Meaning, TextColor = Colors.White };
            var up = CreatePresetActionButton(AppStrings.MoveUp);
            up.Clicked += async (_, _) => { await _labels.MoveAsync(label, -1); await LoadLabelsAsync(); };
            var down = CreatePresetActionButton(AppStrings.MoveDown);
            down.Clicked += async (_, _) => { await _labels.MoveAsync(label, 1); await LoadLabelsAsync(); };
            var edit = CreatePresetActionButton(AppStrings.Edit);
            edit.Clicked += async (_, _) => await EditLabelAsync(label);
            var rename = CreatePresetActionButton(AppStrings.Rename);
            rename.Clicked += async (_, _) =>
            {
                string? name = await DisplayPromptAsync(AppStrings.Rename, AppStrings.LabelName,
                    AppStrings.Confirm, AppStrings.Cancel, initialValue: label.Name);
                if (name == null) return;
                label.Name = name;
                await _labels.SaveAsync(label);
                await LoadLabelsAsync();
            };
            var delete = CreatePresetActionButton(AppStrings.Delete);
            delete.Clicked += async (_, _) => await DeleteLabelAsync(label);
            _labelList.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                Content = new VerticalStackLayout { Spacing = 6,
                    Children = { name, meaning, new FlexLayout { Direction = FlexDirection.Row,
                        Wrap = FlexWrap.Wrap, Children = { up, down, rename, edit, delete } } } }
            });
        }
    }

    private async Task AddLabelAsync()
    {
        if (await LeadLabelFlow.CreateAsync(this, _labels, _stylePresets, _username) != null)
            await LoadLabelsAsync();
    }

    private async Task EditLabelAsync(LeadColorLabel label)
    {
        string? name = await DisplayPromptAsync(label.Id == 0 ? AppStrings.AddLabel : AppStrings.EditLabel,
            AppStrings.LabelName, AppStrings.Confirm, AppStrings.Cancel, initialValue: label.Name);
        if (name == null) return;
        string? meaning = await DisplayPromptAsync(AppStrings.EditLabel, AppStrings.LabelMeaning,
            AppStrings.Confirm, AppStrings.Cancel, initialValue: label.Meaning);
        if (meaning == null) return;
        var presets = await _stylePresets.GetPresetsAsync(_username);
        var result = await StyleSelectionFlow.RunAsync(this, _stylePresets, _username, presets,
            null, label.FillColor, label.FontColor, "#2A2A3E", "#FFFFFF");
        if (result == null) return;
        var resolved = _stylePresets.Resolve(result.StylePresetId,
            result.CustomFillColor, result.CustomFontColor,
            await _stylePresets.GetPresetsAsync(_username));
        label.Name = name;
        label.Meaning = meaning;
        label.FillColor = resolved?.FillColor ?? "#2A2A3E";
        label.FontColor = resolved?.FontColor ?? "#FFFFFF";
        await _labels.SaveAsync(label);
        await LoadLabelsAsync();
    }

    private async Task DeleteLabelAsync(LeadColorLabel label)
    {
        int count = await _labels.CountUsageAsync(label);
        if (!await DisplayAlert(AppStrings.Delete, AppStrings.DeleteLabelMessage(label.Name, count),
                AppStrings.Delete, AppStrings.Cancel)) return;
        await _labels.DeleteAsync(label);
        await LoadLabelsAsync();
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
