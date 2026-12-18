using Specter.Services;

namespace Specter.Views;

public class ConductsPromptPage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;

    private readonly Entry _entry;
    private readonly Label _promptLabel;
    private readonly Button _okButton;
    private readonly Button _cancelButton;
    private readonly TaskCompletionSource<string?> _resultSource = new();
    private bool _isCompleting;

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

        _okButton = new Button
        {
            Text = AppStrings.Ok,
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HorizontalOptions = LayoutOptions.FillAndExpand
        };
        _cancelButton = new Button
        {
            Text = AppStrings.Cancel,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HorizontalOptions = LayoutOptions.FillAndExpand
        };

        _okButton.Clicked += async (_, _) => await CompleteAsync(_entry.Text);
        _cancelButton.Clicked += async (_, _) => await CompleteAsync(null);
        _promptLabel = new Label
        {
            Text = AppStrings.SaleConductsPrompt,
            TextColor = Colors.White,
            FontSize = 16
        };

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(20),
            Spacing = 16,
            Children =
            {
                _promptLabel,
                _entry,
                new HorizontalStackLayout
                {
                    Spacing = 12,
                    Children = { _okButton, _cancelButton }
                }
            }
        };

        NavigatedFrom += (_, _) =>
        {
            if (!_isCompleting)
                _resultSource.TrySetResult(null);
        };
    }

    public Task<string?> WaitForResultAsync() => _resultSource.Task;

    private async Task CompleteAsync(string? result)
    {
        if (_isCompleting || _resultSource.Task.IsCompleted)
            return;

        _isCompleting = true;
        _okButton.IsEnabled = false;
        _cancelButton.IsEnabled = false;
        try
        {
            await DiagnosticNavigation.PopAsync(Navigation);
            Result = result;
            _resultSource.TrySetResult(result);
        }
        catch
        {
            _isCompleting = false;
            _okButton.IsEnabled = true;
            _cancelButton.IsEnabled = true;
            throw;
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SaleConductsEdit;
        _entry.Placeholder = AppStrings.SaleConductsPlaceholder;
        _promptLabel.Text = AppStrings.SaleConductsPrompt;
        _okButton.Text = AppStrings.Ok;
        _cancelButton.Text = AppStrings.Cancel;
    }
}
