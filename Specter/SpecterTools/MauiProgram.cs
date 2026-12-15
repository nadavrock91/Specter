using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using Specter.Services;

namespace SpecterTools;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.ConfigureLifecycleEvents(events =>
        {
            events.AddWindows(windows => windows.OnWindowCreated(window =>
            {
                var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
                var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(handle);
                var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
                var display = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(
                    windowId,
                    Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
                var workArea = display.WorkArea;
                const int width = 350;
                appWindow.Resize(new Windows.Graphics.SizeInt32(width, workArea.Height));
                appWindow.Move(new Windows.Graphics.PointInt32(
                    workArea.X + workArea.Width - width,
                    workArea.Y));
                if (appWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
                {
                    presenter.IsAlwaysOnTop = true;
                    presenter.SetBorderAndTitleBar(true, true);
                }
            }));
        });

        builder.Services.AddSingleton<SharedDataLocationService>();
        builder.Services.AddSingleton<ISpecterDataPathProvider>(provider =>
            provider.GetRequiredService<SharedDataLocationService>());
        builder.Services.AddSingleton<ISharedLanguageStore, SharedLanguageStore>();
        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<PointsService>();
        builder.Services.AddSingleton<ClientDatabaseService>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<MainPage>();
#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
