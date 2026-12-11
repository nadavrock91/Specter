using Specter.Views;

namespace Specter.Services;

public enum AppToolbarDestination
{
    Home,
    Clients,
    Calendar,
    LogObjections,
    ShiftChecklist
}

public sealed class AppToolbarNavigationService
{
    private readonly AuthService _authService;
    private readonly ClientDatabaseService _clientDb;
    private readonly StylePresetService _stylePresets;
    private readonly SemaphoreSlim _navigationLock = new(1, 1);

    public AppToolbarNavigationService(
        AuthService authService,
        ClientDatabaseService clientDb,
        StylePresetService stylePresets)
    {
        _authService = authService;
        _clientDb = clientDb;
        _stylePresets = stylePresets;
    }

    public async Task NavigateAsync(
        LocalizedContentPage sourcePage,
        AppToolbarDestination destination)
    {
        if (IsCurrentDestination(sourcePage, destination))
            return;
        if (!await _navigationLock.WaitAsync(0))
            return;

        try
        {
            var shell = Shell.Current;
            if (shell == null)
                return;

            if (sourcePage is not HomePage)
                await shell.GoToAsync("//home");

            if (destination == AppToolbarDestination.Home)
                return;

            Page destinationPage = CreateDestinationPage(destination);
            await shell.Navigation.PushAsync(destinationPage);
        }
        finally
        {
            _navigationLock.Release();
        }
    }

    public async Task TogglePrivacyAsync(LocalizedContentPage sourcePage)
    {
        if (!await _navigationLock.WaitAsync(0))
            return;

        try
        {
            AppStrings.TogglePrivacy();
            await sourcePage.RefreshAfterPrivacyToggleAsync();
        }
        finally
        {
            _navigationLock.Release();
        }
    }

    private Page CreateDestinationPage(AppToolbarDestination destination)
    {
        string username = _authService.CurrentUsername ?? "";
        return destination switch
        {
            AppToolbarDestination.Clients =>
                new ClientsPage(_authService, _clientDb),
            AppToolbarDestination.Calendar =>
                new CalendarPage(_clientDb, username),
            AppToolbarDestination.LogObjections =>
                new LogObjectionsPage(_clientDb, username),
            AppToolbarDestination.ShiftChecklist =>
                new ShiftChecklistPage(
                    _clientDb, _stylePresets, username),
            _ => throw new ArgumentOutOfRangeException(nameof(destination))
        };
    }

    private static bool IsCurrentDestination(
        Page page,
        AppToolbarDestination destination) => destination switch
        {
            AppToolbarDestination.Home => page is HomePage,
            AppToolbarDestination.Clients => page is ClientsPage,
            AppToolbarDestination.Calendar => page is CalendarPage,
            AppToolbarDestination.LogObjections => page is LogObjectionsPage,
            AppToolbarDestination.ShiftChecklist => page is ShiftChecklistPage,
            _ => false
        };
}
