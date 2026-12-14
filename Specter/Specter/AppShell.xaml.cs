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
                    AddPages(section.Stack, pages);
                    foreach (ShellContent content in section.Items)
                        AddPage(content.Content as Page, pages);
                }
            }

            foreach (var page in pages.OfType<Views.LocalizedContentPage>())
                page.ApplyLanguageAndDirection();
        }

        private static void AddPages(
            IEnumerable<Page?>? source,
            ISet<Page> pages)
        {
            if (source == null) return;
            foreach (var page in source)
                AddPage(page, pages);
        }

        private static void AddPage(Page? page, ISet<Page> pages)
        {
            if (page == null || !pages.Add(page)) return;
            AddPages(page.Navigation.NavigationStack, pages);
            AddPages(page.Navigation.ModalStack, pages);

            if (page is FlyoutPage flyoutPage)
            {
                AddPage(flyoutPage.Flyout, pages);
                AddPage(flyoutPage.Detail, pages);
            }

            if (page is TabbedPage tabbedPage)
                AddPages(tabbedPage.Children, pages);

            if (page is IVisualTreeElement visualTreeElement)
            {
                AddPages(
                    visualTreeElement.GetVisualChildren().OfType<Page?>(),
                    pages);
            }
        }
    }
}
