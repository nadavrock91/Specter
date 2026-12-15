using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace Specter.Services;

public static class SpecterWindowLayout
{
    public const int SidebarWidth = 350;

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr windowHandle);

    private static (AppWindow Window, RectInt32 WorkArea, int SidebarPixels) GetLayout(Microsoft.UI.Xaml.Window nativeWindow)
    {
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(nativeWindow);
        var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(handle);
        var appWindow = AppWindow.GetFromWindowId(windowId);
        var display = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Nearest);
        var dpi = GetDpiForWindow(handle);
        var sidebarPixels = (int)Math.Round(SidebarWidth * dpi / 96.0);
        return (appWindow, display.WorkArea, sidebarPixels);
    }

    public static void PositionMain(Microsoft.UI.Xaml.Window nativeWindow)
    {
        var (window, area, sidebarPixels) = GetLayout(nativeWindow);
        if (window.Presenter is OverlappedPresenter presenter)
            presenter.Restore();
        window.Resize(new SizeInt32(area.Width - sidebarPixels, area.Height));
        window.Move(new PointInt32(area.X, area.Y));
    }

    public static void PositionSidebar(Microsoft.UI.Xaml.Window nativeWindow)
    {
        var (window, area, sidebarPixels) = GetLayout(nativeWindow);
        if (window.Presenter is OverlappedPresenter presenter)
        {
            presenter.Restore();
            presenter.IsAlwaysOnTop = true;
            presenter.SetBorderAndTitleBar(true, true);
        }
        window.Resize(new SizeInt32(sidebarPixels, area.Height));
        window.Move(new PointInt32(area.X + area.Width - sidebarPixels, area.Y));
    }
}
