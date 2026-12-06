using Specter.Services;

namespace Specter.Views;

public sealed class FollowUpDatePickerPage : ContentPage
{
    private readonly DatePicker _datePicker;
    private readonly TaskCompletionSource<DateTime?> _resultSource = new();

    private FollowUpDatePickerPage(string title)
    {
        Title = title;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _datePicker = new DatePicker
        {
            MinimumDate = DateTime.Today,
            Date = DateTime.Today,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E")
        };

        var confirmButton = new Button
        {
            Text = AppStrings.Confirm
        };
        confirmButton.Clicked += async (_, _) =>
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
                confirmButton
            }
        };

        Disappearing += (_, _) => _resultSource.TrySetResult(null);
    }

    public static async Task<DateTime?> PickAsync(INavigation navigation, string title)
    {
        var page = new FollowUpDatePickerPage(title);
        await navigation.PushAsync(page);
        return await page._resultSource.Task;
    }
}
