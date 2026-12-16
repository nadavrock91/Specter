using Specter.Services;

namespace Specter.Views;

public class LoginPage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;

    private readonly AuthService _auth;
    private readonly BackupService _backup;
    private readonly SyncService _sync;
    private readonly DeviceModeService _mode;
    private readonly DatabaseService _accounts;
    private readonly ClientDatabaseService _clients;
    private Button _importButton = null!;
    private Entry _usernameEntry = null!;
    private Entry _passwordEntry = null!;
    private CheckBox _rememberCheckBox = null!;
    private Label _errorLabel = null!;
    private Button _btnTestDev = null!;
    private Button _loginButton = null!;
    private Button _registerButton = null!;
    private Label _rememberLabel = null!;
    private Label _readOnlyLabel = null!;
    private bool _isRestoring;

    public LoginPage(AuthService authService, BackupService backup,
        SyncService sync, DeviceModeService mode, DatabaseService accounts,
        ClientDatabaseService clients)
    {
        _auth = authService;
        _backup = backup;
        _sync = sync;
        _mode = mode;
        _accounts = accounts;
        _clients = clients;
        LoginControlStyles.ApplyTo(Resources);
        BackgroundColor = Color.FromArgb("#1A1A2E");
        BuildUI();
        ApplyLocalizedStrings();
        ConfigureContextActions();
    }

    private void BuildUI()
    {
        _usernameEntry = new Entry
        {
            Placeholder = AppStrings.Username
        };

        _passwordEntry = new Entry
        {
            Placeholder = AppStrings.Password,
            IsPassword = true
        };

        _rememberCheckBox = new CheckBox();
        _errorLabel = new Label
        {
            TextColor = Colors.Red,
            IsVisible = false
        };

        _loginButton = new Button { Text = AppStrings.Login };
        _loginButton.Clicked += OnLoginClicked;

        _registerButton = new Button { Text = AppStrings.Register };
        _registerButton.Clicked += OnRegisterClicked;
        _importButton = new Button { Text = AppStrings.SyncImport };
        _importButton.Clicked += async (_, _) =>
        {
            await Navigation.PushAsync(new SyncSettingsPage(
                _sync, _mode, _accounts, _clients, isImport: true));
        };
        _rememberLabel = new Label
        {
            Text = AppStrings.RememberMe,
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        };
        _readOnlyLabel = new Label
        {
            TextColor = Colors.Orange,
            IsVisible = _mode.IsReadOnly
        };

        var stack = new VerticalStackLayout
        {
            Padding = new Thickness(30),
            Spacing = 16,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = "Specter",
                    FontSize = 42,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center
                },
                _usernameEntry,
                _passwordEntry,
                _readOnlyLabel,
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        _rememberCheckBox,
                        _rememberLabel
                    }
                },
                _errorLabel,
                _loginButton,
                _registerButton,
                _importButton
            }
        };

#if DEBUG
        _btnTestDev = new Button
        {
            Text = AppStrings.CreateTestUser,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 44,
            FontSize = 13,
            Margin = new Thickness(0, 8, 0, 0)
        };
        _btnTestDev.Clicked += async (_, _) => await OnTestDevClickedAsync();
        stack.Children.Add(_btnTestDev);
#endif

        Content = new ScrollView
        {
            Content = stack
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_isRestoring)
            return;

        _isRestoring = true;
        try
        {
            var savedUser = await SecureStorage.GetAsync(AuthService.SessionUserKey);
            var savedPassword = await SecureStorage.GetAsync(AuthService.SessionPasswordKey);

            _usernameEntry.Text = savedUser ?? "";
            _passwordEntry.Text = savedPassword ?? "";
            _rememberCheckBox.IsChecked =
                !string.IsNullOrEmpty(savedUser) && !string.IsNullOrEmpty(savedPassword);

            if (await _auth.TryRestoreSessionAsync())
                await Shell.Current.GoToAsync("//home");
        }
        catch (DatabaseAccessException ex)
        {
            ShowError(AppStrings.DatabaseError(ex.Message));
        }
        catch (Exception ex)
        {
            ShowError(AppStrings.SessionRestoreFailed(ex.Message));
        }
        finally
        {
            _isRestoring = false;
        }
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await RunAuthActionAsync(async () =>
        {
            if (!await _auth.LoginAsync(
                    _usernameEntry.Text ?? "",
                    _passwordEntry.Text ?? ""))
            {
                ShowError(AppStrings.InvalidLogin);
                return false;
            }

            ApplyRememberPreference();
            return true;
        });
    }

    private async void OnRegisterClicked(object? sender, EventArgs e)
    {
        await RunAuthActionAsync(async () =>
        {
            var username = _usernameEntry.Text ?? "";
            var password = _passwordEntry.Text ?? "";

            if (!await _auth.RegisterAsync(username, password))
            {
                ShowError(_auth.LastRegisterError);
                return false;
            }

            if (!await _auth.LoginAsync(username, password))
            {
                ShowError(AppStrings.RegistrationLoginFailed);
                return false;
            }

            ApplyRememberPreference();
            return true;
        });
    }

    private async Task RunAuthActionAsync(Func<Task<bool>> action)
    {
        _errorLabel.IsVisible = false;

        try
        {
            if (await action())
                await Shell.Current.GoToAsync("//home");
        }
        catch (DatabaseAccessException ex)
        {
            ShowError(AppStrings.DatabaseError(ex.Message));
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ApplyRememberPreference()
    {
        if (_rememberCheckBox.IsChecked)
            return;

        SecureStorage.Remove(AuthService.SessionUserKey);
        SecureStorage.Remove(AuthService.SessionPasswordKey);
    }

    private void ShowError(string message)
    {
        _errorLabel.Text = message;
        _errorLabel.IsVisible = true;
    }

    private void ConfigureContextActions()
    {
#if WINDOWS
        HandlerChanged += (_, _) => ConfigureWindowsContextMenu();
#endif
    }

#if WINDOWS
    private void ConfigureWindowsContextMenu()
    {
        if (Handler?.PlatformView is not Microsoft.UI.Xaml.FrameworkElement nativeView)
            return;

        var menu = new Microsoft.UI.Xaml.Controls.MenuFlyout();
        var openDataFolderItem = new Microsoft.UI.Xaml.Controls.MenuFlyoutItem
        {
            Text = AppStrings.OpenDataFolder
        };
        openDataFolderItem.Click += (_, _) => OpenDataFolder();

        var manualBackupItem = new Microsoft.UI.Xaml.Controls.MenuFlyoutItem
        {
            Text = AppStrings.ManualBackup
        };
        manualBackupItem.Click += async (_, _) => await ManualBackupAsync();

        menu.Items.Add(openDataFolderItem);
        if (!_mode.IsReadOnly) menu.Items.Add(manualBackupItem);
        nativeView.ContextFlyout = menu;
    }

    private void OpenDataFolder()
    {
        try
        {
            string folder = FileSystem.AppDataDirectory;
            System.Diagnostics.Process.Start("explorer.exe", folder);
        }
        catch (Exception ex)
        {
            DisplayAlert(AppStrings.Error, ex.Message, AppStrings.Ok);
        }
    }
#endif

    private async Task ManualBackupAsync()
    {
        var result = await _backup.ManualBackupAsync();
        await DisplayAlert(
            result.success ? AppStrings.BackupComplete : AppStrings.BackupFailed,
            result.message, AppStrings.Ok);
    }

#if DEBUG
    private async Task OnTestDevClickedAsync()
    {
        string suffix = Convert.ToHexString(
            System.Security.Cryptography.RandomNumberGenerator.GetBytes(2))
            .ToLowerInvariant();
        string username = $"test_{suffix}";
        string password = "test1234";

        bool registered = await _auth.RegisterAsync(username, password);
        if (!registered)
        {
            _errorLabel.Text = AppStrings.DevRegisterFailed(_auth.LastRegisterError);
            _errorLabel.IsVisible = true;
            return;
        }

        if (!await _auth.LoginAsync(username, password))
        {
            _errorLabel.Text = AppStrings.DevLoginFailed;
            _errorLabel.IsVisible = true;
            return;
        }

        await Shell.Current.GoToAsync("//home");
    }
#endif

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.Login;
        _usernameEntry.Placeholder = AppStrings.Username;
        _passwordEntry.Placeholder = AppStrings.Password;
        _loginButton.Text = AppStrings.Login;
        _registerButton.Text = AppStrings.Register;
        _registerButton.IsVisible = !_mode.IsReadOnly;
        _importButton.Text = AppStrings.SyncImport;
        _readOnlyLabel.Text = AppStrings.ReadOnlyOnDevice;
        _readOnlyLabel.IsVisible = _mode.IsReadOnly;
#if DEBUG
        _btnTestDev.IsVisible = !_mode.IsReadOnly;
#endif
        _rememberLabel.Text = AppStrings.RememberMe;
#if DEBUG
        _btnTestDev.Text = AppStrings.CreateTestUser;
#endif
#if WINDOWS
        ConfigureWindowsContextMenu();
#endif
    }
}
