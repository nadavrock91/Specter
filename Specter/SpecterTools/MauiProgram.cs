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
        LoginControlStyles.ConfigureCursor();

        builder.ConfigureLifecycleEvents(events =>
        {
            events.AddWindows(windows => windows.OnWindowCreated(window =>
            {
                SpecterWindowLayout.PositionSidebar(window);
            }));
        });

        builder.Services.AddSingleton<SharedDataLocationService>();
        builder.Services.AddSingleton<ISpecterDataPathProvider>(provider =>
            provider.GetRequiredService<SharedDataLocationService>());
        builder.Services.AddSingleton<ISharedLanguageStore, SharedLanguageStore>();
        builder.Services.AddSingleton<UploadLockService>();
        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<PointsService>();
        builder.Services.AddSingleton<ClientDatabaseService>();
        builder.Services.AddSingleton<ILegacyLeadSettingsSource, ToolsLegacyLeadSettingsSource>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<MainPage>();
#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
