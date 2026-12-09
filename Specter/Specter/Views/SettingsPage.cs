using Specter.Services;
using Specter.Models;

namespace Specter.Views;

public class SettingsPage : LocalizedContentPage
{
    private readonly StylePresetService _stylePresets;
    private readonly string _username;
    private readonly Label _leadsHeading;
    private readonly Label _calendarExpiryLabel;
    private readonly Label _calendarExpiryStatusLabel;
    private readonly Switch _calendarExpirySwitch;
    private readonly Entry _calendarExpiryDaysEntry;
    private readonly Label _stylePresetsHeading;
    private readonly Button _addStylePresetButton;
    private readonly VerticalStackLayout _stylePresetList;
    private List<StylePreset> _presets = new();

    public SettingsPage(StylePresetService stylePresets, string username)
    {
        _stylePresets = stylePresets;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        var calendarExpiryPreference = CalendarLeadExpiryService.GetPreference();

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

        _calendarExpiryDaysEntry = new Entry
        {
            Text = calendarExpiryPreference.Days.ToString(),
            Keyboard = Keyboard.Numeric,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            HorizontalTextAlignment = TextAlignment.End,
            WidthRequest = 90,
            IsEnabled = calendarExpiryPreference.ExpireOverdueLeads
        };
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
                    calendarExpirySection,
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
        await LoadPresetsAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SettingsTitle;
        _leadsHeading.Text = AppStrings.LeadsSettingsHeading;
        _calendarExpiryLabel.Text = AppStrings.ExpireOverdueCalendarLeads;
        _stylePresetsHeading.Text = AppStrings.StylePresetsHeading;
        _addStylePresetButton.Text = AppStrings.AddStylePreset;
        UpdateCalendarExpiryStatus();
        RenderPresets();
    }

    private void OnCalendarExpiryToggled(object? sender, ToggledEventArgs e)
    {
        CalendarLeadExpiryService.SetEnabled(e.Value);
        _calendarExpiryDaysEntry.IsEnabled = e.Value;
        UpdateCalendarExpiryStatus();
    }

    private void OnCalendarExpiryDaysCommitted(object? sender, EventArgs e)
    {
        int days = int.TryParse(_calendarExpiryDaysEntry.Text, out int parsedDays)
            ? Math.Clamp(parsedDays, 0, 36500)
            : CalendarLeadExpiryPreference.Default.Days;
        CalendarLeadExpiryService.SetDays(days);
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
}
