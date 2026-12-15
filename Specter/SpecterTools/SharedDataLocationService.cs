using Specter.Services;
using Windows.Storage.Pickers;

namespace SpecterTools;

public sealed class SharedDataLocationService : ISpecterDataPathProvider
{
    private const string PreferenceKey = "specter_tools_data_directory";
    private const string AccountFile = "specter.db";
    private const string OperationalFile = "specter_clients.db";
    private string? _dataDirectory;

    public string DataDirectory => _dataDirectory ??
        throw new InvalidOperationException("The Specter data location has not been selected.");
    public bool AllowDatabaseCreation => false;
    public bool IsResolved => _dataDirectory != null;
    public bool HasRequiredDatabases => IsValid(_dataDirectory);

    public bool TryResolve()
    {
        string saved = Preferences.Get(PreferenceKey, "");
        if (IsValid(saved))
        {
            _dataDirectory = Path.GetFullPath(saved);
            return true;
        }

        string packages = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Packages");
        if (!Directory.Exists(packages))
            return false;

        string? discovered = Directory.EnumerateDirectories(packages)
            .Select(directory => Path.Combine(directory, "LocalState"))
            .Where(IsValid)
            .OrderByDescending(directory =>
                Math.Max(
                    File.GetLastWriteTimeUtc(Path.Combine(directory, AccountFile)).Ticks,
                    File.GetLastWriteTimeUtc(Path.Combine(directory, OperationalFile)).Ticks))
            .FirstOrDefault();
        if (discovered == null)
            return false;

        Set(discovered);
        return true;
    }

    public async Task<bool> PickAsync()
    {
        var picker = new FolderPicker();
        picker.FileTypeFilter.Add("*");
        var nativeWindow = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView;
        if (nativeWindow == null)
            return false;
        WinRT.Interop.InitializeWithWindow.Initialize(
            picker,
            WinRT.Interop.WindowNative.GetWindowHandle(nativeWindow));
        var folder = await picker.PickSingleFolderAsync();
        if (folder == null || !IsValid(folder.Path))
            return false;
        Set(folder.Path);
        return true;
    }

    public void Reset()
    {
        _dataDirectory = null;
        Preferences.Remove(PreferenceKey);
    }

    private void Set(string directory)
    {
        _dataDirectory = Path.GetFullPath(directory);
        Preferences.Set(PreferenceKey, _dataDirectory);
    }

    private static bool IsValid(string? directory) =>
        !string.IsNullOrWhiteSpace(directory) &&
        File.Exists(Path.Combine(directory, AccountFile)) &&
        File.Exists(Path.Combine(directory, OperationalFile));
}
