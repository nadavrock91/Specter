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
            try
            {
                string path = Path.Combine(_paths.DataDirectory, FileName);
                bool exists = File.Exists(path);
                DiagnosticLog.Write($"UploadLock read path={path} exists={exists} fileHandleHeld=false");
                return exists;
            }
            catch (InvalidOperationException exception)
            {
                DiagnosticLog.Write($"UploadLock read path=<unresolved> exists=false fileHandleHeld=false exception={Describe(exception)}");
                return false; // SpecterTools has not selected a folder yet.
            }
        }
    }

    public void SetLocked(bool locked, string reason = "unspecified")
    {
        string directory = _paths.DataDirectory;
        string path = Path.Combine(directory, FileName);
        bool existedBefore = File.Exists(path);
        DiagnosticLog.Write($"UploadLock transition requested locked={locked} reason={reason} path={path} existedBefore={existedBefore} fileHandleHeld=false");
        if (locked)
        {
            Directory.CreateDirectory(directory);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                DiagnosticLog.Write($"UploadLock create write temporary={temporary} operationOpensAndClosesFile=true currentFileHandleHeld=false");
                File.WriteAllText(temporary, "locked");
                DiagnosticLog.Write($"UploadLock create write complete temporary={temporary} fileHandleHeld=false");
                DiagnosticLog.Write($"UploadLock create move temporary={temporary} path={path} overwrite=true fileHandleHeld=false");
                File.Move(temporary, path, overwrite: true);
                DiagnosticLog.Write($"UploadLock created path={path} existsAfter={File.Exists(path)} reason={reason} fileHandleHeld=false");
            }
            catch (Exception exception)
            {
                DiagnosticLog.Write($"UploadLock create failed path={path} exception={Describe(exception)} existsAfter={File.Exists(path)} fileHandleHeld=false");
                throw;
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    DiagnosticLog.Write($"UploadLock temporary delete path={temporary} fileHandleHeld=false");
                    File.Delete(temporary);
                }
            }
        }
        else
        {
            try
            {
                if (File.Exists(path))
                {
                    DiagnosticLog.Write($"UploadLock delete attempt path={path} fileHandleHeld=false");
                    File.Delete(path);
                }
                DiagnosticLog.Write($"UploadLock delete result path={path} existedBefore={existedBefore} existsAfter={File.Exists(path)} reason={reason} fileHandleHeld=false");
            }
            catch (Exception exception)
            {
                DiagnosticLog.Write($"UploadLock delete failed path={path} exception={Describe(exception)} existsAfter={File.Exists(path)} fileHandleHeld=false");
                throw;
            }
        }
        NotifyChanged($"SetLocked({locked}) reason={reason}");
    }

    public void StartWatching()
    {
#if WINDOWS
        StopWatching();
        string directory;
        try { directory = _paths.DataDirectory; }
        catch (InvalidOperationException)
        {
            DiagnosticLog.Write("UploadLock watcher not started path=<unresolved> fileHandleHeld=false");
            return;
        }
        if (!Directory.Exists(directory))
        {
            DiagnosticLog.Write($"UploadLock watcher not started directory={directory} reason=missing fileHandleHeld=false");
            return;
        }
        _watcher = new FileSystemWatcher(directory, FileName)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
            EnableRaisingEvents = true
        };
        _watcher.Created += HandleFileChanged;
        _watcher.Deleted += HandleFileChanged;
        _watcher.Changed += HandleFileChanged;
        _watcher.Renamed += HandleFileChanged;
        DiagnosticLog.Write($"UploadLock watcher started path={Path.Combine(directory, FileName)} watcherHoldsDirectoryHandle=true lockFileHandleHeld=false");
#endif
        NotifyChanged("watcher startup check");
    }

    public void StopWatching()
    {
#if WINDOWS
        _watcher?.Dispose();
        _watcher = null;
#endif
    }

    private void HandleFileChanged(object sender, FileSystemEventArgs args)
    {
        string oldPath = args is RenamedEventArgs renamed ? $" oldPath={renamed.OldFullPath}" : "";
        DiagnosticLog.Write($"UploadLock watcher event={args.ChangeType} path={args.FullPath}{oldPath} fileHandleHeld=false");
        NotifyChanged($"watcher {args.ChangeType}");
    }

    private void NotifyChanged(string reason) => MainThread.BeginInvokeOnMainThread(() =>
    {
        bool locked = IsLocked;
        var listeners = Changed?.GetInvocationList().Cast<Action<bool>>().ToArray() ?? [];
        DiagnosticLog.Write($"UploadLock notify reason={reason} locked={locked} listeners={listeners.Length}");
        foreach (Action<bool> listener in listeners)
        {
            string target = listener.Target?.GetType().FullName ?? "<static>";
            DiagnosticLog.Write($"UploadLock notify recipient={target} reason={reason} locked={locked}");
            try { listener(locked); }
            catch (Exception exception)
            {
                DiagnosticLog.Write($"UploadLock notify recipient failed={target} exception={Describe(exception)}");
                Debug.WriteLine($"[UploadLock.Changed] {exception}");
            }
        }
    });

    private static string Describe(Exception exception) =>
        $"{exception.GetType().FullName} message={exception.Message} HResult=0x{exception.HResult:X8}";

    public void Dispose() => StopWatching();
}
