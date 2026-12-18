namespace Specter
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Navigating += (_, e) => Services.DiagnosticLog.Write(
                $"Shell Navigating source={e.Source} {Services.DiagnosticLog.StackState(Navigation)}");
            Navigated += (_, e) =>
            {
                Services.DiagnosticLog.Write(
                    $"Shell Navigated source={e.Source} {Services.DiagnosticLog.StackState(Navigation)}");
#if WINDOWS
                Services.WindowsNavigationDiagnostics.Scan();
#endif
            };
            ApplyLanguageAndDirection();
            Services.AppStrings.LanguageChanged += HandleLanguageChanged;
        }

        private void HandleLanguageChanged() =>
            MainThread.BeginInvokeOnMainThread(ApplyLanguageAndDirection);

        private void ApplyLanguageAndDirection()
        {
            LoginShellContent.Title = Services.AppStrings.Login;
            HomeShellContent.Title = Services.AppStrings.HomeTitle;
            ClientsShellContent.Title = Services.AppStrings.ClientsTitle;
            Views.LocalizedContentPage.ApplyLanguageAndDirectionToLivePages();
        }
    }
}
