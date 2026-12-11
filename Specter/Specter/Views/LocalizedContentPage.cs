using Specter.Services;

namespace Specter.Views;

public abstract class LocalizedContentPage : ContentPage
{
    private bool _isListeningForLanguageChanges;
    private AppToolbar? _toolbar;

    protected virtual bool ShowSharedToolbar => true;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        EnsureSharedToolbar();
        if (!_isListeningForLanguageChanges)
        {
            AppStrings.LanguageChanged += HandleLanguageChanged;
            _isListeningForLanguageChanges = true;
        }

        ApplyPageAndToolbarStrings();
    }

    protected override void OnDisappearing()
    {
        if (_isListeningForLanguageChanges)
        {
            AppStrings.LanguageChanged -= HandleLanguageChanged;
            _isListeningForLanguageChanges = false;
        }

        base.OnDisappearing();
    }

    protected abstract void ApplyLocalizedStrings();

    protected virtual Task RefreshPrivacyContentAsync() => Task.CompletedTask;

    internal async Task RefreshAfterPrivacyToggleAsync()
    {
        ApplyPageAndToolbarStrings();
        await RefreshPrivacyContentAsync();
    }

    private void EnsureSharedToolbar()
    {
        if (!ShowSharedToolbar || _toolbar != null || Content == null)
            return;

        var navigation = Handler?.MauiContext?.Services.GetService(
            typeof(AppToolbarNavigationService)) as AppToolbarNavigationService;
        if (navigation == null)
            return;

        View pageContent = Content;
        Content = null;
        _toolbar = new AppToolbar(this, navigation);
        var host = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        host.Add(_toolbar, 0, 0);
        host.Add(pageContent, 0, 1);
        Content = host;
    }

    private void ApplyPageAndToolbarStrings()
    {
        ApplyLocalizedStrings();
        _toolbar?.ApplyLocalizedStrings();
    }

    private void HandleLanguageChanged() =>
        MainThread.BeginInvokeOnMainThread(ApplyPageAndToolbarStrings);
}
