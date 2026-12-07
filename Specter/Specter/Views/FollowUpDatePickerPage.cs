using Specter.Services;

namespace Specter.Views;

public sealed class FollowUpDatePickerPage : LocalizedContentPage
{
    private readonly DatePicker _datePicker;
    private readonly Func<string> _titleFactory;
    private readonly Button _confirmButton;
    private readonly Button _tomorrowButton;
    private readonly Button _threeDaysButton;
    private readonly Button _nextWeekButton;
    private readonly Button _thirtyDaysButton;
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
        _confirmButton.Clicked += async (_, _) => await CompleteAsync(_datePicker.Date);

        _tomorrowButton = CreatePresetButton();
        _threeDaysButton = CreatePresetButton();
        _nextWeekButton = CreatePresetButton();
        _thirtyDaysButton = CreatePresetButton();

        _tomorrowButton.Clicked += async (_, _) =>
            await CompleteAsync(DateTime.Today.AddDays(1));
        _threeDaysButton.Clicked += async (_, _) =>
            await CompleteAsync(DateTime.Today.AddDays(3));
        _nextWeekButton.Clicked += async (_, _) =>
            await CompleteAsync(DateTime.Today.AddDays(7));
        _thirtyDaysButton.Clicked += async (_, _) =>
            await CompleteAsync(DateTime.Today.AddDays(30));

        var presetGrid = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        presetGrid.Add(_tomorrowButton, 0, 0);
        presetGrid.Add(_threeDaysButton, 1, 0);
        presetGrid.Add(_nextWeekButton, 2, 0);
        presetGrid.Add(_thirtyDaysButton, 3, 0);

        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    presetGrid,
                    _datePicker,
                    _confirmButton
                }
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

    private static Button CreatePresetButton() => new()
    {
        FontSize = 12,
        Padding = new Thickness(6, 10)
    };

    private async Task CompleteAsync(DateTime date)
    {
        if (!_resultSource.TrySetResult(date.Date))
            return;

        await Navigation.PopAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _titleFactory();
        _confirmButton.Text = AppStrings.Confirm;
        _tomorrowButton.Text = AppStrings.Tomorrow;
        _threeDaysButton.Text = AppStrings.InThreeDays;
        _nextWeekButton.Text = AppStrings.NextWeek;
        _thirtyDaysButton.Text = AppStrings.InThirtyDays;
    }
}
