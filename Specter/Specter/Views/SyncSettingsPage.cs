using Specter.Services;

namespace Specter.Views;

public sealed class SyncSettingsPage : LocalizedContentPage
{
    private readonly SyncService _sync;
    private readonly DeviceModeService _mode;
    private readonly DatabaseService _accounts;
    private readonly ClientDatabaseService _clients;
    private readonly bool _isImport;
    private readonly Label _warning = new() { TextColor = Colors.Orange };
    private readonly Label _status = new() { TextColor = Colors.White };
    private readonly Label _lastUpload = new() { TextColor = Colors.White };
    private readonly Label _lastDownload = new() { TextColor = Colors.White };
    private readonly Label _roleLabel = new() { TextColor = Colors.White };
    private readonly Label _urlLabel = new() { TextColor = Colors.White };
    private readonly Label _userLabel = new() { TextColor = Colors.White };
    private readonly Label _passwordLabel = new() { TextColor = Colors.White };
    private readonly Label _databasePasswordLabel = new() { TextColor = Colors.White };
    private readonly Picker _role = new() { TextColor = Colors.White };
    private readonly Entry _url = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Entry _user = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Entry _password = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E"), IsPassword = true };
    private readonly Entry _databasePassword = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E"), IsPassword = true };
    private readonly Button _save = new();
    private readonly Button _register = new();
    private readonly Button _upload = new();
    private readonly Button _download = new();
    private bool _busy;
    private enum StatusKind { None, Saved, Registered, Uploaded, Downloaded, Failed }
    private StatusKind _statusKind;
    private string _statusDetail = "";

    protected override bool ShowSharedToolbar => !_isImport;

    public SyncSettingsPage(SyncService sync, DeviceModeService mode,
        DatabaseService accounts, ClientDatabaseService clients, bool isImport = false)
    {
        _sync = sync;
        _mode = mode;
        _accounts = accounts;
        _clients = clients;
        _isImport = isImport;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _role.Items.Add(AppStrings.SyncMaster);
        _role.Items.Add(AppStrings.SyncSecondary);
        _role.SelectedIndex = isImport ? 1 : mode.IsReadOnly ? 1 : 0;
        _role.IsEnabled = !isImport;
        _url.Text = mode.ServerUrl;
        _databasePassword.IsVisible = isImport;
        _databasePasswordLabel.IsVisible = isImport;
        _save.Clicked += async (_, _) => await RunAsync(SaveAsync);
        _register.Clicked += async (_, _) => await RunAsync(RegisterAsync);
        _upload.Clicked += async (_, _) => await RunAsync(UploadAsync);
        _download.Clicked += async (_, _) => await RunAsync(DownloadAsync);
        _role.SelectedIndexChanged += (_, _) => UpdateButtons();

        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = 22, Spacing = 12,
            Children = { _warning, _roleLabel, _role, _urlLabel, _url,
                _userLabel, _user, _passwordLabel, _password,
                _databasePasswordLabel, _databasePassword,
                _save, _register, _upload, _download,
                _lastUpload, _lastDownload, _status }
        }};
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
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
        _warning.Text = AppStrings.SyncMasterWarning;
        _roleLabel.Text = AppStrings.SyncDeviceRole;
        _role.Items[0] = AppStrings.SyncMaster;
        _role.Items[1] = AppStrings.SyncSecondary;
        _urlLabel.Text = AppStrings.SyncServerUrl;
        _userLabel.Text = AppStrings.SyncUsername;
        _passwordLabel.Text = AppStrings.SyncPassword;
        _databasePasswordLabel.Text = AppStrings.SyncDatabasePassword;
        _save.Text = AppStrings.SyncSaveCredentials;
        _register.Text = AppStrings.SyncRegister;
        _upload.Text = AppStrings.SyncUpload;
        _download.Text = AppStrings.SyncDownload;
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
        bool secondary = _isImport || _role.SelectedIndex == 1;
        _upload.IsVisible = !secondary;
        _download.IsVisible = secondary;
        _save.IsEnabled = !_busy;
        _register.IsEnabled = !_busy;
        _upload.IsEnabled = !_busy;
        _download.IsEnabled = !_busy;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy) return;
        _busy = true;
        UpdateButtons();
        try { await action(); }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Sync] {exception}");
            _statusKind = StatusKind.Failed;
            _statusDetail = exception.Message;
        }
        finally { _busy = false; UpdateButtons(); ApplyLocalizedStrings(); }
    }

    private async Task SaveAsync()
    {
        _mode.ServerUrl = _url.Text ?? "";
        if (!string.IsNullOrWhiteSpace(_password.Text))
            await _mode.SaveCredentialsAsync(_user.Text ?? "", _password.Text);
        if (!_isImport)
        {
            var chosen = _role.SelectedIndex == 1 ? DeviceModeService.Mode.Secondary : DeviceModeService.Mode.Master;
            if (_mode.CurrentMode != chosen)
            {
                await _accounts.CloseConnectionAsync();
                await _clients.CloseConnectionAsync();
                _mode.SetMode(chosen);
            }
        }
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
        await _sync.UploadAsync();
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
        if (_isImport)
        {
            var previous = _mode.CurrentMode;
            _mode.SetMode(DeviceModeService.Mode.Secondary);
            try { await _sync.DownloadAsync(password); }
            catch { _mode.SetMode(previous); throw; }
            _statusKind = StatusKind.Downloaded;
            await Navigation.PopAsync();
            return;
        }
        await SaveAsync();
        await _sync.DownloadAsync(password);
        _statusKind = StatusKind.Downloaded;
    }
}
