using Specter.Services;

namespace Specter.Views;

public sealed class SyncSettingsPage : LocalizedContentPage
{
    private readonly SyncService _sync;
    private readonly SyncConfigurationService _mode;
    private readonly DatabaseService _accounts;
    private readonly bool _isImport;
    private readonly Label _status = new() { TextColor = Colors.White };
    private readonly Label _lastUpload = new() { TextColor = Colors.White };
    private readonly Label _lastDownload = new() { TextColor = Colors.White };
    private readonly Label _urlLabel = new() { TextColor = Colors.White };
    private readonly Label _userLabel = new() { TextColor = Colors.White };
    private readonly Label _passwordLabel = new() { TextColor = Colors.White };
    private readonly Label _databasePasswordLabel = new() { TextColor = Colors.White };
    private readonly Entry _url = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Entry _user = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Entry _password = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E"), IsPassword = true };
    private readonly Entry _databasePassword = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E"), IsPassword = true };
    private readonly Label _lockAfterUploadLabel = new() { TextColor = Colors.White, VerticalTextAlignment = TextAlignment.Center };
    private readonly Switch _lockAfterUploadSwitch = new();
    private readonly Button _save = new();
    private readonly Button _register = new();
    private readonly Button _upload = new();
    private readonly Button _download = new();
    private bool _busy;
    private enum Operation { None, Upload, Download }
    private Operation _operation;
    private enum StatusKind { None, Saved, Registered, Uploaded, Downloaded, Failed }
    private StatusKind _statusKind;
    private string _statusDetail = "";

    protected override bool ShowSharedToolbar => !_isImport;

    public SyncSettingsPage(SyncService sync, SyncConfigurationService mode,
        DatabaseService accounts, bool isImport = false)
    {
        _sync = sync;
        _mode = mode;
        _accounts = accounts;
        _isImport = isImport;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _url.Text = mode.ServerUrl;
        _databasePassword.IsVisible = isImport;
        _databasePasswordLabel.IsVisible = isImport;
        _lockAfterUploadSwitch.IsToggled = mode.LockAfterUpload;
        _lockAfterUploadSwitch.Toggled += (_, e) => _mode.LockAfterUpload = e.Value;
        var lockAfterUploadRow = new Grid
        {
            IsVisible = !isImport,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        lockAfterUploadRow.Add(_lockAfterUploadLabel, 0, 0);
        lockAfterUploadRow.Add(_lockAfterUploadSwitch, 1, 0);
        _save.Clicked += async (_, _) => await RunAsync(SaveAsync);
        _register.Clicked += async (_, _) => await RunAsync(RegisterAsync);
        _upload.Clicked += async (_, _) => await RunAsync(UploadAsync, Operation.Upload);
        _download.Clicked += async (_, _) => await RunAsync(DownloadAsync, Operation.Download);

        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = 22, Spacing = 12,
            Children = { _urlLabel, _url,
                _userLabel, _user, _passwordLabel, _password,
                _databasePasswordLabel, _databasePassword,
                lockAfterUploadRow, _save, _register, _upload, _download,
                _lastUpload, _lastDownload, _status }
        }};
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        try
        {
            var credentials = await _mode.GetCredentialsAsync();
            _user.Text = credentials.Username;
        }
        catch (Exception exception)
        {
            _statusKind = StatusKind.Failed;
            _statusDetail = exception.Message;
            ApplyLocalizedStrings();
        }
        UpdateButtons();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _isImport ? AppStrings.SyncImport : AppStrings.SyncTitle;
        _urlLabel.Text = AppStrings.SyncServerUrl;
        _userLabel.Text = AppStrings.SyncUsername;
        _passwordLabel.Text = AppStrings.SyncPassword;
        _databasePasswordLabel.Text = AppStrings.SyncDatabasePassword;
        _lockAfterUploadLabel.Text = AppStrings.SyncLockAfterUpload;
        _save.Text = AppStrings.SyncSaveCredentials;
        _register.Text = AppStrings.SyncRegister;
        _upload.Text = _busy && _operation == Operation.Upload
            ? AppStrings.SyncUploading : AppStrings.SyncUpload;
        _download.Text = _busy && _operation == Operation.Download
            ? AppStrings.SyncDownloading : AppStrings.SyncDownload;
        _lastUpload.Text = AppStrings.SyncLastUpload(_mode.LastUploadUtc);
        _lastDownload.Text = AppStrings.SyncLastDownload(_mode.LastDownloadUtc);
        _status.Text = _statusKind switch
        {
            StatusKind.Saved => AppStrings.SyncSaved,
            StatusKind.Registered => AppStrings.SyncRegistered,
            StatusKind.Uploaded => AppStrings.SyncUploadComplete,
            StatusKind.Downloaded => AppStrings.SyncDownloadComplete,
            StatusKind.Failed => AppStrings.SyncFailed(_statusDetail),
            _ => ""
        };
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        _upload.IsVisible = !_isImport;
        _download.IsVisible = true;
        _save.IsEnabled = !_busy;
        _lockAfterUploadSwitch.IsEnabled = !_busy;
        _register.IsEnabled = !_busy;
        _upload.IsEnabled = !_busy;
        _download.IsEnabled = !_busy;
    }

    private async Task RunAsync(Func<Task> action, Operation operation = Operation.None)
    {
        if (_busy) return;
        _busy = true;
        _operation = operation;
        ApplyLocalizedStrings();
        try { await action(); }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Sync] {exception}");
            _statusKind = StatusKind.Failed;
            _statusDetail = exception.Message;
        }
        finally { _busy = false; _operation = Operation.None; UpdateButtons(); ApplyLocalizedStrings(); }
    }

    private async Task SaveAsync()
    {
        _mode.ServerUrl = _url.Text ?? "";
        if (!string.IsNullOrWhiteSpace(_password.Text))
            await _mode.SaveCredentialsAsync(_user.Text ?? "", _password.Text);
        _statusKind = StatusKind.Saved;
    }

    private async Task RegisterAsync()
    {
        _mode.ServerUrl = _url.Text ?? "";
        await _sync.RegisterAsync(_user.Text ?? "", _password.Text ?? "");
        _statusKind = StatusKind.Registered;
    }

    private async Task UploadAsync()
    {
        await SaveAsync();
        if (await SyncFlow.UploadAsync(this, _sync))
            _statusKind = StatusKind.Uploaded;
    }

    private async Task DownloadAsync()
    {
        _mode.ServerUrl = _url.Text ?? "";
        if (!string.IsNullOrWhiteSpace(_password.Text))
            await _mode.SaveCredentialsAsync(_user.Text ?? "", _password.Text);
        string password = _isImport ? _databasePassword.Text ?? "" : _accounts.GetDbPassword() ?? "";
        if (string.IsNullOrEmpty(password))
            throw new InvalidOperationException(AppStrings.SyncDatabasePasswordRequired);
        await SaveAsync();
        if (await SyncFlow.DownloadAsync(this, _sync, password))
        {
            _statusKind = StatusKind.Downloaded;
            if (_isImport) await DiagnosticNavigation.PopAsync(Navigation);
        }
    }
}
