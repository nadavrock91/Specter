using Specter.Services;

namespace Specter.Views;

public class ConductsPromptPage : ContentPage
{
    private readonly Entry _entry;
    private readonly TaskCompletionSource<string?> _resultSource = new();

    public string? Result { get; private set; }

    public ConductsPromptPage(string existingValue)
    {
        Title = AppStrings.SaleConductsEdit;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _entry = new Entry
        {
            Text = existingValue,
            Placeholder = AppStrings.SaleConductsPlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        };

        var okButton = new Button
        {
            Text = AppStrings.Ok,
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HorizontalOptions = LayoutOptions.FillAndExpand
        };
        var cancelButton = new Button
        {
            Text = AppStrings.Cancel,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HorizontalOptions = LayoutOptions.FillAndExpand
        };

        okButton.Clicked += async (_, _) => await CompleteAsync(_entry.Text);
        cancelButton.Clicked += async (_, _) => await CompleteAsync(null);

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(20),
            Spacing = 16,
            Children =
            {
                new Label
                {
                    Text = AppStrings.SaleConductsPrompt,
                    TextColor = Colors.White,
                    FontSize = 16
                },
                _entry,
                new HorizontalStackLayout
                {
                    Spacing = 12,
                    Children = { okButton, cancelButton }
                }
            }
        };
    }

    public Task<string?> WaitForResultAsync() => _resultSource.Task;

    private async Task CompleteAsync(string? result)
    {
        Result = result;
        await Navigation.PopAsync();
        _resultSource.TrySetResult(result);
    }
}
