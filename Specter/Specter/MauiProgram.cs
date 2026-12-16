using Microsoft.Extensions.Logging;

using CommunityToolkit.Maui;
using Specter.Services;
using Specter.Views;

namespace Specter
{
    public static class MauiProgram
    {
        internal static IServiceProvider? AppServices { get; private set; }

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            LoginControlStyles.ConfigureCursor();

#if WINDOWS
            Microsoft.Maui.Handlers.WindowHandler.Mapper.AppendToMapping(nameof(IWindow), (handler, view) =>
            {
                var nativeWindow = handler.PlatformView;
                nativeWindow.Activate();
                SpecterWindowLayout.PositionMain(nativeWindow);
            });

            Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("FixClipboard", (handler, view) =>
            {
                if (handler.PlatformView is Microsoft.UI.Xaml.Controls.TextBox tb)
                {
                    tb.IsReadOnly = false;
                    tb.AcceptsReturn = true;
                }
            });
#endif

            builder.Services.AddSingleton<DeviceModeService>();
            builder.Services.AddSingleton<IDeviceAccessPolicy>(provider =>
                provider.GetRequiredService<DeviceModeService>());
            builder.Services.AddSingleton<ISpecterDataPathProvider, SpecterAppDataPathProvider>();
            builder.Services.AddSingleton<ISharedLanguageStore, SharedLanguageStore>();
            builder.Services.AddSingleton<DatabaseService>();
            builder.Services.AddSingleton<PointsService>();
            builder.Services.AddSingleton<ClientDatabaseService>();
            builder.Services.AddSingleton<StylePresetService>();
            builder.Services.AddSingleton<AppToolbarNavigationService>();
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<BackupService>();
            builder.Services.AddSingleton<SyncService>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<ClientsPage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            var app = builder.Build();
            AppServices = app.Services;
            app.Services.GetRequiredService<DeviceModeService>().ModeChanged += () =>
                MainThread.BeginInvokeOnMainThread(
                    LocalizedContentPage.ApplyLanguageAndDirectionToLivePages);
            return app;
        }
    }
}
