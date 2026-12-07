using Specter.Services;

namespace Specter.Views;

public abstract class LocalizedContentPage : ContentPage
{
    private bool _isListeningForLanguageChanges;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_isListeningForLanguageChanges)
        {
            AppStrings.LanguageChanged += HandleLanguageChanged;
            _isListeningForLanguageChanges = true;
        }

        ApplyLocalizedStrings();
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

    private void HandleLanguageChanged() =>
        MainThread.BeginInvokeOnMainThread(ApplyLocalizedStrings);
}
