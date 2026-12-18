namespace Specter.Services;

public static class DiagnosticNavigation
{
    public static async Task PushAsync(INavigation navigation, Page page)
    {
        string before = DiagnosticLog.StackState(navigation);
        DiagnosticLog.Write($"NAV Push begin from={DiagnosticLog.PageName(Shell.Current?.CurrentPage)} " +
            $"to={DiagnosticLog.PageName(page)} {before}");
        try
        {
            await navigation.PushAsync(page);
            DiagnosticLog.Write($"NAV Push end to={DiagnosticLog.PageName(page)} " +
                DiagnosticLog.StackState(navigation));
        }
        catch (Exception exception)
        {
            DiagnosticLog.Fatal("NAV Push failed", exception,
                $"to={DiagnosticLog.PageName(page)} before={before} after={DiagnosticLog.StackState(navigation)}");
            throw;
        }
    }

    public static async Task<Page?> PopAsync(INavigation navigation)
    {
        string before = DiagnosticLog.StackState(navigation);
        DiagnosticLog.Write($"NAV Pop begin from={StackPageName(navigation, modal: false, previous: false)} " +
            $"to={StackPageName(navigation, modal: false, previous: true)} {before}");
        try
        {
            var page = await navigation.PopAsync();
            DiagnosticLog.Write($"NAV Pop end from={DiagnosticLog.PageName(page)} " +
                $"to={StackPageName(navigation, modal: false, previous: false)} " +
                DiagnosticLog.StackState(navigation));
            return page;
        }
        catch (Exception exception)
        {
            DiagnosticLog.Fatal("NAV Pop failed", exception,
                $"before={before} after={DiagnosticLog.StackState(navigation)}");
            throw;
        }
    }

    public static async Task PushModalAsync(INavigation navigation, Page page)
    {
        string before = DiagnosticLog.StackState(navigation);
        DiagnosticLog.Write($"NAV ModalPush begin from={DiagnosticLog.PageName(Shell.Current?.CurrentPage)} " +
            $"to={DiagnosticLog.PageName(page)} {before}");
        try
        {
            await navigation.PushModalAsync(page);
            DiagnosticLog.Write($"NAV ModalPush end to={DiagnosticLog.PageName(page)} " +
                DiagnosticLog.StackState(navigation));
        }
        catch (Exception exception)
        {
            DiagnosticLog.Fatal("NAV ModalPush failed", exception,
                $"to={DiagnosticLog.PageName(page)} before={before} after={DiagnosticLog.StackState(navigation)}");
            throw;
        }
    }

    public static async Task<Page?> PopModalAsync(INavigation navigation)
    {
        string before = DiagnosticLog.StackState(navigation);
        DiagnosticLog.Write($"NAV ModalPop begin from={StackPageName(navigation, modal: true, previous: false)} " +
            $"to={StackPageName(navigation, modal: true, previous: true)} {before}");
        try
        {
            var page = await navigation.PopModalAsync();
            DiagnosticLog.Write($"NAV ModalPop end from={DiagnosticLog.PageName(page)} " +
                $"to={StackPageName(navigation, modal: true, previous: false)} " +
                DiagnosticLog.StackState(navigation));
            return page;
        }
        catch (Exception exception)
        {
            DiagnosticLog.Fatal("NAV ModalPop failed", exception,
                $"before={before} after={DiagnosticLog.StackState(navigation)}");
            throw;
        }
    }

    public static async Task GoToAsync(Shell shell, string route)
    {
        string before = DiagnosticLog.StackState(shell.Navigation);
        string from = DiagnosticLog.PageName(shell.CurrentPage);
        DiagnosticLog.Write($"NAV ShellRoute begin from={from} to=<pending> {before}");
        try
        {
            await shell.GoToAsync(route);
            DiagnosticLog.Write($"NAV ShellRoute end from={from} to={DiagnosticLog.PageName(shell.CurrentPage)} " +
                DiagnosticLog.StackState(shell.Navigation));
        }
        catch (Exception exception)
        {
            DiagnosticLog.Fatal("NAV ShellRoute failed", exception,
                $"before={before} after={DiagnosticLog.StackState(shell.Navigation)}");
            throw;
        }
    }

    private static string StackPageName(INavigation navigation, bool modal, bool previous)
    {
        try
        {
            var stack = modal ? navigation.ModalStack : navigation.NavigationStack;
            Page? page = stack.Reverse().Skip(previous ? 1 : 0).FirstOrDefault();
            if (page == null && modal) page = navigation.NavigationStack.LastOrDefault();
            return DiagnosticLog.PageName(page);
        }
        catch { return "<unavailable>"; }
    }
}
