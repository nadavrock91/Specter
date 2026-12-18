using Specter.Services;

namespace Specter.Views;

public sealed record ColorSelectionResult(
    string FillColor,
    string FontColor,
    bool SaveAsPreset,
    string PresetName);

public class ColorSelectionPage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;

    private static readonly string[] Palette =
    [
        "#1A1A2E", "#2A2A3E", "#1565C0", "#2E7D32", "#C62828",
        "#6A1B9A", "#EF6C00", "#F9A825", "#FFFFFF", "#000000"
    ];

    private readonly TaskCompletionSource<ColorSelectionResult?> _resultSource =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Label _fillLabel;
    private readonly Label _fontLabel;
    private readonly Label _previewLabel;
    private readonly Entry _fillEntry;
    private readonly Entry _fontEntry;
    private readonly Label _saveAsPresetLabel;
    private readonly Switch _saveAsPresetSwitch;
    private readonly Entry _presetNameEntry;
    private readonly Button _confirmButton;
    private readonly Button _cancelButton;
    private readonly Frame _previewCard;
    private bool _resultPending;

    public ColorSelectionPage(
        string initialFillColor,
        string initialFontColor,
        bool allowSaveAsPreset)
    {
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _fillLabel = CreateHeading();
        _fontLabel = CreateHeading();
        _fillEntry = CreateHexEntry(initialFillColor);
        _fontEntry = CreateHexEntry(initialFontColor);
        _previewLabel = new Label
        {
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _previewCard = new Frame
        {
            BorderColor = Color.FromArgb("#707070"),
            CornerRadius = 8,
            Padding = new Thickness(16),
            HasShadow = false,
            Content = _previewLabel
        };

        _saveAsPresetLabel = new Label
        {
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        };
        _saveAsPresetSwitch = new Switch();
        _presetNameEntry = new Entry
        {
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            PlaceholderColor = Color.FromArgb("#888")
        };
        _presetNameEntry.IsVisible = false;
        _saveAsPresetSwitch.Toggled += (_, e) => _presetNameEntry.IsVisible = e.Value;

        var saveRow = new Grid
        {
            IsVisible = allowSaveAsPreset,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        saveRow.Add(_saveAsPresetLabel, 0, 0);
        saveRow.Add(_saveAsPresetSwitch, 1, 0);

        _confirmButton = CreateActionButton("#1565C0");
        _cancelButton = CreateActionButton("#424242");
        _confirmButton.Clicked += async (_, _) => await CompleteAsync();
        _cancelButton.Clicked += async (_, _) => await CancelAsync();

        _fillEntry.TextChanged += (_, _) => UpdatePreview();
        _fontEntry.TextChanged += (_, _) => UpdatePreview();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Spacing = 14,
                Children =
                {
                    _fillLabel,
                    CreatePalette(_fillEntry),
                    _fillEntry,
                    _fontLabel,
                    CreatePalette(_fontEntry),
                    _fontEntry,
                    _previewCard,
                    saveRow,
                    _presetNameEntry,
                    new HorizontalStackLayout
                    {
                        Spacing = 10,
                        HorizontalOptions = LayoutOptions.End,
                        Children = { _cancelButton, _confirmButton }
                    }
                }
            }
        };

        ApplyLocalizedStrings();
        UpdatePreview();
    }

    public Task<ColorSelectionResult?> GetResultAsync() => _resultSource.Task;

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (!_resultPending)
            _resultSource.TrySetResult(null);
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ColorSelectionTitle;
        _fillLabel.Text = AppStrings.FillColor;
        _fontLabel.Text = AppStrings.FontColor;
        _fillEntry.Placeholder = AppStrings.HexColorPlaceholder;
        _fontEntry.Placeholder = AppStrings.HexColorPlaceholder;
        _previewLabel.Text = AppStrings.ColorPreview;
        _saveAsPresetLabel.Text = AppStrings.SaveAsPreset;
        _presetNameEntry.Placeholder = AppStrings.PresetName;
        _confirmButton.Text = AppStrings.Confirm;
        _cancelButton.Text = AppStrings.Cancel;
    }

    private async Task CompleteAsync()
    {
        if (!StylePresetService.TryNormalizeHex(_fillEntry.Text, out string fill) ||
            !StylePresetService.TryNormalizeHex(_fontEntry.Text, out string font))
        {
            await DisplayAlert(
                AppStrings.InvalidHexColorTitle,
                AppStrings.InvalidHexColorMessage,
                AppStrings.Ok);
            return;
        }

        _resultPending = true;
        var result = new ColorSelectionResult(
            fill,
            font,
            _saveAsPresetSwitch.IsToggled,
            _presetNameEntry.Text ?? "");
        await DiagnosticNavigation.PopAsync(Navigation);
        _resultSource.TrySetResult(result);
    }

    private async Task CancelAsync()
    {
        _resultPending = true;
        await DiagnosticNavigation.PopAsync(Navigation);
        _resultSource.TrySetResult(null);
    }

    private void UpdatePreview()
    {
        if (!StylePresetService.TryNormalizeHex(_fillEntry.Text, out string fill) ||
            !StylePresetService.TryNormalizeHex(_fontEntry.Text, out string font))
            return;

        StyleColorHelper.Apply(
            _previewCard,
            [_previewLabel],
            new ResolvedStyleColors(fill, font),
            Color.FromArgb("#2A2A3E"),
            Colors.White);
    }

    private static ScrollView CreatePalette(Entry targetEntry)
    {
        var swatches = new HorizontalStackLayout { Spacing = 8 };
        foreach (string colorCode in Palette)
        {
            var swatch = new Button
            {
                Text = "",
                WidthRequest = 42,
                HeightRequest = 42,
                CornerRadius = 8,
                BackgroundColor = Color.FromArgb(colorCode),
                BorderColor = Color.FromArgb("#888888"),
                BorderWidth = 1
            };
            swatch.Clicked += (_, _) => targetEntry.Text = colorCode;
            swatches.Children.Add(swatch);
        }

        return new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = swatches
        };
    }

    private static Label CreateHeading() => new()
    {
        FontSize = 17,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White
    };

    private static Entry CreateHexEntry(string text) => AppLayout.KeepLeftToRight(new Entry
    {
        Text = text,
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        PlaceholderColor = Color.FromArgb("#888888")
    });

    private static Button CreateActionButton(string backgroundColor) => new()
    {
        BackgroundColor = Color.FromArgb(backgroundColor),
        TextColor = Colors.White,
        CornerRadius = 8
    };
}
