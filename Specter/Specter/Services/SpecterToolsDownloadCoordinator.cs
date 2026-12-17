using System.Diagnostics;

namespace Specter.Services;

// SpecterTools is a separate Windows process that may hold the WAL shared-memory files.
internal static class SpecterToolsDownloadCoordinator
{
    public static async Task<IReadOnlyList<string>> CloseForReplacementAsync()
    {
#if WINDOWS
        var processes = Process.GetProcessesByName("SpecterTools");
        var restartPaths = new List<string>();
        var tracked = new List<(Process Process, string Path)>();
        try
        {
            foreach (var process in processes)
            {
                if (process.HasExited) continue;
                string? path = process.MainModule?.FileName;
                if (string.IsNullOrWhiteSpace(path))
                    throw new InvalidOperationException(AppStrings.SyncCloseSpecterTools);
                restartPaths.Add(path);
                tracked.Add((process, path));
            }

            foreach (var process in processes)
            {
                if (process.HasExited) continue;
                process.CloseMainWindow();
                using (var gracefulTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(3)))
                {
                    try { await process.WaitForExitAsync(gracefulTimeout.Token); }
                    catch (OperationCanceledException) { }
                }
                if (!process.HasExited)
                {
                    process.Kill();
                    using var killTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    try { await process.WaitForExitAsync(killTimeout.Token); }
                    catch (OperationCanceledException) { }
                }
                if (!process.HasExited)
                    throw new InvalidOperationException(AppStrings.SyncCloseSpecterTools);
            }
            return restartPaths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[Sync.SpecterTools.Close] {exception}");
            var stoppedPaths = tracked.Where(item => item.Process.HasExited)
                .Select(item => item.Path)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            Restart(stoppedPaths);
            throw new InvalidOperationException(AppStrings.SyncCloseSpecterTools, exception);
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
#else
        // Android has no SpecterTools companion process or shared Windows LocalState.
        return [];
#endif
    }

    public static bool Restart(IReadOnlyList<string> executablePaths)
    {
#if WINDOWS
        bool allStarted = true;
        foreach (string path in executablePaths)
        {
            try
            {
                if (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }) == null)
                    allStarted = false;
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"[Sync.SpecterTools.Restart] {exception}");
                allStarted = false;
            }
        }
        return allStarted;
#else
        return true;
#endif
    }
}
