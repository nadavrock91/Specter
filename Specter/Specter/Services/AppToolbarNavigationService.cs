using Specter.Views;

namespace Specter.Services;

public sealed class AppToolbarNavigationService
{
    private readonly AuthService _authService;
    private readonly ClientDatabaseService _clientDb;
    private readonly StylePresetService _stylePresets;
    private readonly PointsService _points;
    private readonly SyncService _sync;
    private readonly SyncConfigurationService _configuration;
    private readonly DatabaseService _accounts;
    private readonly BackupService _backup;
    private readonly SemaphoreSlim _navigationLock = new(1, 1);

    public AppToolbarNavigationService(
        AuthService authService,
        ClientDatabaseService clientDb,
        StylePresetService stylePresets,
        PointsService points, SyncService sync, SyncConfigurationService configuration,
        DatabaseService accounts, BackupService backup)
    {
        _authService = authService;
        _clientDb = clientDb;
        _stylePresets = stylePresets;
        _points = points;
        _sync = sync;
        _configuration = configuration;
        _accounts = accounts;
        _backup = backup;
    }

    public async Task ExecuteAsync(LocalizedContentPage page, AppDestinationDefinition item)
    {
        switch (item.Action)
        {
            case AppDestinationAction.Navigate:
                await NavigateAsync(page, item.Destination); break;
            case AppDestinationAction.QuickCall:
                await LogQuickCallAsync(); break;
            case AppDestinationAction.Privacy:
                await TogglePrivacyAsync(page); break;
            case AppDestinationAction.Language:
                AppStrings.Toggle(); break;
            case AppDestinationAction.Logout:
                if (!await _navigationLock.WaitAsync(0)) return;
                try
                {
                    await _backup.AutoBackupAsync("logout");
                    await _authService.Logout();
                    await DiagnosticNavigation.GoToAsync(Shell.Current, "//login");
                }
                finally { _navigationLock.Release(); }
                break;
            case AppDestinationAction.Upload:
                await UploadAsync(page); break;
            case AppDestinationAction.Download:
                await DownloadAsync(page); break;
            case AppDestinationAction.AutoArchiveReview:
                await AutoArchiveReviewFlow.TryOpenAsync(page, _clientDb,
                    _authService.CurrentUsername ?? "", manual: true);
                break;
        }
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
                await DiagnosticNavigation.GoToAsync(shell, "//home");

            if (destination == AppToolbarDestination.Home)
                return;

            Page destinationPage = CreateDestinationPage(destination);
            await DiagnosticNavigation.PushAsync(shell.Navigation, destinationPage);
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

    public async Task LogQuickCallAsync()
    {
        if (!await _navigationLock.WaitAsync(0))
            return;

        try
        {
            await _points.RecordActionAsync(
                _clientDb,
                _authService.CurrentUsername ?? "",
                PointActionCodes.CallAttempt);
        }
        finally
        {
            _navigationLock.Release();
        }
    }

    public Task<bool> UploadAsync(LocalizedContentPage page) =>
        SyncFlow.UploadAsync(page, _sync);

    public Task<bool> DownloadAsync(LocalizedContentPage page)
    {
        string password = _accounts.GetDbPassword() ?? "";
        if (string.IsNullOrEmpty(password))
            throw new InvalidOperationException(AppStrings.SyncDatabasePasswordRequired);
        return SyncFlow.DownloadAsync(page, _sync, password);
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
            AppToolbarDestination.Queue =>
                new TodayQueuePage(_clientDb, username),
            AppToolbarDestination.MustCall =>
                new MustCallPage(_clientDb, username),
            AppToolbarDestination.Points =>
                new PointsPage(_clientDb, _points, username),
            AppToolbarDestination.LogObjections =>
                new LogObjectionsPage(_clientDb, username),
            AppToolbarDestination.Objections =>
                new ObjectionsPage(_clientDb, username),
            AppToolbarDestination.ShiftChecklist =>
                new ShiftChecklistPage(
                    _clientDb, _stylePresets, username),
            AppToolbarDestination.Expired =>
                new ExpiredClientsPage(_clientDb, username),
            AppToolbarDestination.Archived =>
                new ArchivedClientsPage(_clientDb, username),
            AppToolbarDestination.Lookouts =>
                new LookoutsPage(_clientDb, username),
            AppToolbarDestination.Stats =>
                new StatsPage(_clientDb, username),
            AppToolbarDestination.Calls =>
                new CallsPage(_clientDb, _points, username),
            AppToolbarDestination.Sales =>
                new SalesPage(_clientDb, username),
            AppToolbarDestination.SalesGame =>
                new SalesGamePage(_clientDb, _points, username),
            AppToolbarDestination.Settings =>
                new SettingsPage(_stylePresets, _clientDb, username),
            AppToolbarDestination.Sync =>
                new SyncSettingsPage(_sync, _configuration, _accounts),
            AppToolbarDestination.Commands =>
                new CommandsPage(_clientDb, _points, username),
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
            AppToolbarDestination.Queue => page is TodayQueuePage,
            AppToolbarDestination.MustCall => page is MustCallPage,
            AppToolbarDestination.Points => page is PointsPage,
            AppToolbarDestination.LogObjections => page is LogObjectionsPage,
            AppToolbarDestination.Objections => page is ObjectionsPage,
            AppToolbarDestination.ShiftChecklist => page is ShiftChecklistPage,
            AppToolbarDestination.Expired => page is ExpiredClientsPage,
            AppToolbarDestination.Archived => page is ArchivedClientsPage,
            AppToolbarDestination.Lookouts => page is LookoutsPage,
            AppToolbarDestination.Stats => page is StatsPage,
            AppToolbarDestination.Calls => page is CallsPage,
            AppToolbarDestination.Sales => page is SalesPage,
            AppToolbarDestination.SalesGame => page is SalesGamePage,
            AppToolbarDestination.Settings => page is SettingsPage,
            AppToolbarDestination.Sync => page is SyncSettingsPage,
            AppToolbarDestination.Commands => page is CommandsPage or CommandReferencePage,
            _ => false
        };
}
