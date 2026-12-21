using Microsoft.Extensions.DependencyInjection;

namespace Specter
{
    public partial class App : Application
    {
        private readonly Services.AuthService _auth;
        private readonly Services.PointsService _points;

        public App(
            Services.ISharedLanguageStore languageStore,
            Services.AuthService auth,
            Services.PointsService points,
            Services.UploadLockService uploadLock)
        {
            Services.DiagnosticLog.Start();
            _auth = auth;
            _points = points;
            Services.AppStrings.ConfigureLanguageStore(languageStore);
            Services.AppStrings.Initialize();
            languageStore.Write(Services.AppStrings.Language);
            Services.DiagnosticLog.Write($"UploadLock Specter startup locked={uploadLock.IsLocked} log={Services.DiagnosticLog.PathOnThisDevice}");
            uploadLock.StartWatching();
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new AppShell());
            window.Activated += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(_auth.CurrentUsername))
                    _points.NotifyExternalChanges(_auth.CurrentUsername);
            };
            return window;
        }
    }
}
