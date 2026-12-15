using Specter.Services;

namespace SpecterTools;

public partial class App : Application
{
    private readonly MainPage _mainPage;

    public App(
        MainPage mainPage,
        SharedDataLocationService locations,
        ISharedLanguageStore languageStore)
    {
        _mainPage = mainPage;
        locations.TryResolve();
        if (locations.IsResolved)
            AppStrings.ConfigureLanguageStore(languageStore);
        AppStrings.Initialize();
        mainPage.Reload();
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_mainPage) { Title = AppStrings.ToolsTitle };
        window.Activated += async (_, _) => await _mainPage.RefreshFromExternalAsync();
        return window;
    }
}
