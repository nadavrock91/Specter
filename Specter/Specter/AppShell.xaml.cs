namespace Specter
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            ApplyLocalizedStrings();
            Services.AppStrings.LanguageChanged += ApplyLocalizedStrings;
        }

        private void ApplyLocalizedStrings()
        {
            LoginShellContent.Title = Services.AppStrings.Login;
            HomeShellContent.Title = Services.AppStrings.HomeTitle;
            ClientsShellContent.Title = Services.AppStrings.ClientsTitle;
        }
    }
}
