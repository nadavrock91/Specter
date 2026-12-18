using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class StylePresetPickerPage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;

    private readonly TaskCompletionSource<StylePreset?> _resultSource =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Button _cancelButton;
    private bool _resultPending;

    public StylePresetPickerPage(IEnumerable<StylePreset> presets)
    {
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _cancelButton = new Button
        {
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8
        };
        _cancelButton.Clicked += async (_, _) => await CloseAsync(null);

        var list = new VerticalStackLayout { Spacing = 10 };
        foreach (var preset in presets)
        {
            var label = new Label
            {
                Text = preset.Name,
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center
            };
            var card = new Frame
            {
                BorderColor = Color.FromArgb("#707070"),
                CornerRadius = 8,
                Padding = new Thickness(16),
                HasShadow = false,
                Content = label
            };
            StyleColorHelper.Apply(
                card,
                [label],
                new ResolvedStyleColors(preset.FillColor, preset.FontColor),
                Color.FromArgb("#2A2A3E"),
                Colors.White);

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await CloseAsync(preset);
            card.GestureRecognizers.Add(tap);
            list.Children.Add(card);
        }
        list.Children.Add(_cancelButton);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Children = { list }
            }
        };
        ApplyLocalizedStrings();
    }

    public Task<StylePreset?> GetResultAsync() => _resultSource.Task;

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (!_resultPending)
            _resultSource.TrySetResult(null);
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ChooseStylePreset;
        _cancelButton.Text = AppStrings.Cancel;
    }

    private async Task CloseAsync(StylePreset? result)
    {
        if (_resultPending) return;
        _resultPending = true;
        await DiagnosticNavigation.PopAsync(Navigation);
        _resultSource.TrySetResult(result);
    }
}
