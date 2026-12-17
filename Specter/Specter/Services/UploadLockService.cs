using System.Diagnostics;

namespace Specter.Services;

// Device-local state: never include this file in the uploaded database bundle.
public sealed class UploadLockService : IDisposable
{
    private const string FileName = "specter_upload.lock";
    private readonly ISpecterDataPathProvider _paths;
#if WINDOWS
    private FileSystemWatcher? _watcher;
#endif

    public UploadLockService(ISpecterDataPathProvider paths) => _paths = paths;

    public event Action<bool>? Changed;

    public bool IsLocked
    {
        get
        {
            try { return File.Exists(Path.Combine(_paths.DataDirectory, FileName)); }
            catch (InvalidOperationException) { return false; } // SpecterTools has not selected a folder yet.
        }
    }

    public void SetLocked(bool locked)
    {
        string directory = _paths.DataDirectory;
        string path = Path.Combine(directory, FileName);
        if (locked)
        {
            Directory.CreateDirectory(directory);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, "locked");
                File.Move(temporary, path, overwrite: true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        else if (File.Exists(path))
        {
            File.Delete(path);
        }
        NotifyChanged();
    }

    public void StartWatching()
    {
#if WINDOWS
        StopWatching();
        string directory;
        try { directory = _paths.DataDirectory; }
        catch (InvalidOperationException) { return; }
        if (!Directory.Exists(directory)) return;
        _watcher = new FileSystemWatcher(directory, FileName)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
            EnableRaisingEvents = true
        };
        _watcher.Created += HandleFileChanged;
        _watcher.Deleted += HandleFileChanged;
        _watcher.Changed += HandleFileChanged;
        _watcher.Renamed += HandleFileChanged;
#endif
        NotifyChanged();
    }

    public void StopWatching()
    {
#if WINDOWS
        _watcher?.Dispose();
        _watcher = null;
#endif
    }

    private void HandleFileChanged(object sender, FileSystemEventArgs args) => NotifyChanged();

    private void NotifyChanged() => MainThread.BeginInvokeOnMainThread(() =>
    {
        bool locked = IsLocked;
        foreach (Action<bool> listener in Changed?.GetInvocationList().Cast<Action<bool>>() ?? [])
        {
            try { listener(locked); }
            catch (Exception exception) { Debug.WriteLine($"[UploadLock.Changed] {exception}"); }
        }
    });

    public void Dispose() => StopWatching();
}
