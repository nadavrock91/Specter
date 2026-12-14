namespace Specter
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            ApplyLanguageAndDirection();
            Services.AppStrings.LanguageChanged += HandleLanguageChanged;
        }

        private void HandleLanguageChanged() =>
            MainThread.BeginInvokeOnMainThread(ApplyLanguageAndDirection);

        private void ApplyLanguageAndDirection()
        {
            Services.AppLayout.ApplyDirection(this);
            LoginShellContent.Title = Services.AppStrings.Login;
            HomeShellContent.Title = Services.AppStrings.HomeTitle;
            ClientsShellContent.Title = Services.AppStrings.ClientsTitle;
            Views.LocalizedContentPage.ApplyLanguageAndDirectionToLivePages();
        }
    }
}
