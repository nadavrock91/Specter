using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NativeFrame = Microsoft.UI.Xaml.Controls.Frame;

namespace Specter.Services;

internal static class WindowsNavigationDiagnostics
{
    private static readonly HashSet<NativeFrame> AttachedFrames = new(ReferenceEqualityComparer.Instance);
    private static Microsoft.UI.Xaml.Window? _window;

    internal static void Attach(Microsoft.UI.Xaml.Window window)
    {
        try
        {
            if (ReferenceEquals(_window, window))
            {
                Scan();
                return;
            }
            _window = window;
            window.Activated += (_, _) => Scan();
            if (window.Content is FrameworkElement content)
                content.Loaded += (_, _) => Scan();
            Scan();
        }
        catch { /* Diagnostics must not change navigation behavior. */ }
    }

    internal static void Scan()
    {
        try
        {
            if (_window?.Content is DependencyObject root)
                ScanTree(root);
        }
        catch { /* Diagnostics must not change navigation behavior. */ }
    }

    private static void ScanTree(DependencyObject node)
    {
        if (node is NativeFrame frame && AttachedFrames.Add(frame))
        {
            frame.NavigationFailed += (_, e) =>
            {
                try
                {
                    DiagnosticLog.Fatal("WinUI.Frame.NavigationFailed", e.Exception,
                        $"target={e.SourcePageType?.FullName ?? "<unknown>"} " +
                        DiagnosticLog.StackState(Shell.Current?.Navigation));
                }
                catch { /* Diagnostics must not change navigation behavior. */ }
                // Leave e.Handled untouched so crash and debugger behavior stay unchanged.
            };
        }
        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int index = 0; index < count; index++)
            ScanTree(VisualTreeHelper.GetChild(node, index));
    }
}
