using Specter.Services;

namespace Specter.Views;

public sealed class FollowUpDatePickerPage : LocalizedContentPage
{
    private readonly DatePicker _datePicker;
    private readonly Func<string> _titleFactory;
    private readonly Button _confirmButton;
    private readonly TaskCompletionSource<DateTime?> _resultSource = new();

    private FollowUpDatePickerPage(Func<string> titleFactory)
    {
        _titleFactory = titleFactory;
        Title = _titleFactory();
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _datePicker = new DatePicker
        {
            MinimumDate = DateTime.Today,
            Date = DateTime.Today,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E")
        };

        _confirmButton = new Button
        {
            Text = AppStrings.Confirm
        };
        _confirmButton.Clicked += async (_, _) =>
        {
            _resultSource.TrySetResult(_datePicker.Date);
            await Navigation.PopAsync();
        };

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 12,
            Children =
            {
                _datePicker,
                _confirmButton
            }
        };

        Disappearing += (_, _) => _resultSource.TrySetResult(null);
    }

    public static async Task<DateTime?> PickAsync(INavigation navigation, Func<string> titleFactory)
    {
        var page = new FollowUpDatePickerPage(titleFactory);
        await navigation.PushAsync(page);
        return await page._resultSource.Task;
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _titleFactory();
        _confirmButton.Text = AppStrings.Confirm;
    }
}
