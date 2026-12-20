using Specter.Services;

namespace Specter.Views;

public sealed class FollowUpDatePickerPage : LocalizedContentPage
{
    private static DateTime? _lastConfirmedDate;

    protected override bool ShowSharedToolbar => false;

    private readonly DatePicker _datePicker;
    private readonly Func<string> _titleFactory;
    private readonly Button _confirmButton;
    private readonly Button _todayButton;
    private readonly Button _tomorrowButton;
    private readonly Button _threeDaysButton;
    private readonly Button _nextWeekButton;
    private readonly Button _thirtyDaysButton;
    private readonly Button _minusOneDayButton;
    private readonly Button _minusThreeDaysButton;
    private readonly Button _minusSevenDaysButton;
    private readonly Button _minusThirtyDaysButton;
    private readonly TaskCompletionSource<DateTime?> _resultSource = new();
    private bool _isCompleting;

    private FollowUpDatePickerPage(Func<string> titleFactory)
    {
        _titleFactory = titleFactory;
        Title = _titleFactory();
        BackgroundColor = Color.FromArgb("#1A1A2E");

        DateTime today = DateTime.Today;
        DateTime initialDate = GetInitialDate();
        _datePicker = AppLayout.KeepLeftToRight(new DatePicker
        {
            MinimumDate = today,
            Date = initialDate,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E")
        });

        _todayButton = new Button();
        _todayButton.Clicked += (_, _) => SelectToday();

        _confirmButton = new Button
        {
            Text = AppStrings.Confirm
        };
        _confirmButton.Clicked += async (_, _) => await CompleteAsync(_datePicker.Date);

        _tomorrowButton = CreatePresetButton();
        _threeDaysButton = CreatePresetButton();
        _nextWeekButton = CreatePresetButton();
        _thirtyDaysButton = CreatePresetButton();
        _minusOneDayButton = CreatePresetButton();
        _minusThreeDaysButton = CreatePresetButton();
        _minusSevenDaysButton = CreatePresetButton();
        _minusThirtyDaysButton = CreatePresetButton();

        _tomorrowButton.Clicked += (_, _) => AddDaysToSelectedDate(1);
        _threeDaysButton.Clicked += (_, _) => AddDaysToSelectedDate(3);
        _nextWeekButton.Clicked += (_, _) => AddDaysToSelectedDate(7);
        _thirtyDaysButton.Clicked += (_, _) => AddDaysToSelectedDate(30);
        _minusOneDayButton.Clicked += (_, _) => AddDaysToSelectedDate(-1);
        _minusThreeDaysButton.Clicked += (_, _) => AddDaysToSelectedDate(-3);
        _minusSevenDaysButton.Clicked += (_, _) => AddDaysToSelectedDate(-7);
        _minusThirtyDaysButton.Clicked += (_, _) => AddDaysToSelectedDate(-30);

        var presetGrid = new Grid
        {
            ColumnSpacing = 8,
            RowSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            }
        };
        presetGrid.Add(_tomorrowButton, 0, 0);
        presetGrid.Add(_threeDaysButton, 1, 0);
        presetGrid.Add(_nextWeekButton, 2, 0);
        presetGrid.Add(_thirtyDaysButton, 3, 0);
        presetGrid.Add(_minusOneDayButton, 0, 1);
        presetGrid.Add(_minusThreeDaysButton, 1, 1);
        presetGrid.Add(_minusSevenDaysButton, 2, 1);
        presetGrid.Add(_minusThirtyDaysButton, 3, 1);

        var dateRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        dateRow.Add(_datePicker, 0, 0);
        dateRow.Add(_todayButton, 1, 0);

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
                    dateRow,
                    _confirmButton
                }
            }
        };

        NavigatedFrom += (_, _) =>
        {
            if (!_isCompleting)
                _resultSource.TrySetResult(null);
        };
    }

    public static async Task<DateTime?> PickAsync(INavigation navigation, Func<string> titleFactory)
    {
        var page = new FollowUpDatePickerPage(titleFactory);
        DiagnosticLog.Write("DatePicker opened request " + DiagnosticLog.StackState(navigation));
        await DiagnosticNavigation.PushAsync(navigation, page);
        DiagnosticLog.Write("DatePicker push finished " + DiagnosticLog.StackState(navigation));
        var result = await page._resultSource.Task;
        DiagnosticLog.Write($"DatePicker result returned canceled={result == null} " +
            DiagnosticLog.StackState(navigation));
        return result;
    }

    internal static DateTime GetInitialDate()
    {
        DateTime today = DateTime.Today;
        return _lastConfirmedDate?.Date >= today
            ? _lastConfirmedDate.Value.Date
            : today;
    }

    private static Button CreatePresetButton() => new()
    {
        FontSize = 12,
        Padding = new Thickness(6, 10)
    };

    private async Task CompleteAsync(DateTime date)
    {
        if (_isCompleting || _resultSource.Task.IsCompleted)
            return;

        _isCompleting = true;
        _confirmButton.IsEnabled = false;
        DiagnosticLog.Write("DatePicker confirmed " + DiagnosticLog.StackState(Navigation));
        try
        {
            await DiagnosticNavigation.PopAsync(Navigation);
            DiagnosticLog.Write("DatePicker popped " + DiagnosticLog.StackState(Navigation));
            _lastConfirmedDate = date.Date;
            _resultSource.TrySetResult(date.Date);
            DiagnosticLog.Write("DatePicker result set " + DiagnosticLog.StackState(Navigation));
        }
        catch
        {
            _isCompleting = false;
            _confirmButton.IsEnabled = true;
            throw;
        }
    }

    private void AddDaysToSelectedDate(int days)
    {
        _datePicker.Date = ShiftDate(_datePicker.Date, days, _datePicker.MinimumDate);
    }

    internal static DateTime ShiftDate(DateTime date, int days, DateTime minimumDate)
    {
        DateTime adjustedDate = date.AddDays(days);
        return adjustedDate < minimumDate ? minimumDate : adjustedDate;
    }

    private void SelectToday()
    {
        DateTime today = DateTime.Today;
        _datePicker.MinimumDate = today;
        _datePicker.Date = today;
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _titleFactory();
        _confirmButton.Text = AppStrings.Confirm;
        _todayButton.Text = AppStrings.Today;
        _tomorrowButton.Text = AppStrings.AddOneDay;
        _threeDaysButton.Text = AppStrings.AddThreeDays;
        _nextWeekButton.Text = AppStrings.AddSevenDays;
        _thirtyDaysButton.Text = AppStrings.AddThirtyDays;
        _minusOneDayButton.Text = AppStrings.SubtractOneDay;
        _minusThreeDaysButton.Text = AppStrings.SubtractThreeDays;
        _minusSevenDaysButton.Text = AppStrings.SubtractSevenDays;
        _minusThirtyDaysButton.Text = AppStrings.SubtractThirtyDays;
    }
}
