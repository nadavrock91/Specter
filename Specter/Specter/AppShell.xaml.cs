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

            var pages = new HashSet<Page>();
            AddPages(Navigation.NavigationStack, pages);
            AddPages(Navigation.ModalStack, pages);
            foreach (ShellItem item in Items)
            {
                foreach (ShellSection section in item.Items)
                {
                    foreach (ShellContent content in section.Items)
                    {
                        if (content.Content is Page page)
                            AddPage(page, pages);
                    }
                }
            }

            foreach (var page in pages.OfType<Views.LocalizedContentPage>())
                page.ApplyLanguageAndDirection();
        }

        private static void AddPages(
            IEnumerable<Page> source,
            ISet<Page> pages)
        {
            foreach (var page in source)
                AddPage(page, pages);
        }

        private static void AddPage(Page page, ISet<Page> pages)
        {
            if (!pages.Add(page)) return;
            AddPages(page.Navigation.NavigationStack, pages);
            AddPages(page.Navigation.ModalStack, pages);
        }
    }
}
