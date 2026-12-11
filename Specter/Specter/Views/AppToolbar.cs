using Specter.Services;

namespace Specter.Views;

public sealed class AppToolbar : ContentView
{
    private readonly LocalizedContentPage _owner;
    private readonly AppToolbarNavigationService _navigation;
    private readonly List<Button> _buttons = new();
    private readonly Button _homeButton;
    private readonly Button _clientsButton;
    private readonly Button _calendarButton;
    private readonly Button _logObjectionsButton;
    private readonly Button _checklistButton;
    private readonly Button _privacyButton;
    private bool _isActionRunning;

    public AppToolbar(
        LocalizedContentPage owner,
        AppToolbarNavigationService navigation)
    {
        _owner = owner;
        _navigation = navigation;
        BackgroundColor = Color.FromArgb("#24243A");
        Padding = new Thickness(6, 4);

        _homeButton = CreateButton();
        _clientsButton = CreateButton();
        _calendarButton = CreateButton();
        _logObjectionsButton = CreateButton();
        _checklistButton = CreateButton();
        _privacyButton = CreateButton();

        _homeButton.Clicked += async (_, _) => await NavigateAsync(
            AppToolbarDestination.Home);
        _clientsButton.Clicked += async (_, _) => await NavigateAsync(
            AppToolbarDestination.Clients);
        _calendarButton.Clicked += async (_, _) => await NavigateAsync(
            AppToolbarDestination.Calendar);
        _logObjectionsButton.Clicked += async (_, _) => await NavigateAsync(
            AppToolbarDestination.LogObjections);
        _checklistButton.Clicked += async (_, _) => await NavigateAsync(
            AppToolbarDestination.ShiftChecklist);
        _privacyButton.Clicked += async (_, _) => await RunActionAsync(
            () => _navigation.TogglePrivacyAsync(_owner));

        var row = new HorizontalStackLayout
        {
            Spacing = 6,
            Children =
            {
                _homeButton,
                _clientsButton,
                _calendarButton,
                _logObjectionsButton,
                _checklistButton,
                _privacyButton
            }
        };
        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = row
        };
        ApplyLocalizedStrings();
    }

    public void ApplyLocalizedStrings()
    {
        _homeButton.Text = AppStrings.HomeTitle;
        _clientsButton.Text = AppStrings.ClientsTitle;
        _calendarButton.Text = AppStrings.CalendarTitle;
        _logObjectionsButton.Text = AppStrings.LogObjectionsButton;
        _checklistButton.Text = AppStrings.ToolbarChecklist;
        _privacyButton.Text = AppStrings.PrivacyMode
            ? AppStrings.ToolbarPrivacyOn
            : AppStrings.ToolbarPrivacyOff;
    }

    private async Task NavigateAsync(AppToolbarDestination destination) =>
        await RunActionAsync(() => _navigation.NavigateAsync(_owner, destination));

    private async Task RunActionAsync(Func<Task> action)
    {
        if (_isActionRunning)
            return;

        _isActionRunning = true;
        SetButtonsEnabled(false);
        try
        {
            await action();
        }
        finally
        {
            SetButtonsEnabled(true);
            _isActionRunning = false;
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        foreach (var button in _buttons)
            button.IsEnabled = enabled;
    }

    private Button CreateButton()
    {
        var button = new Button
        {
            FontSize = 11,
            HeightRequest = 34,
            Padding = new Thickness(10, 0),
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 6
        };
        _buttons.Add(button);
        return button;
    }
}
