using System.Diagnostics;
using Specter.Services;

namespace Specter.Views;

public abstract class LocalizedContentPage : ContentPage
{
    private static readonly object LivePagesLock = new();
    private static readonly List<WeakReference<LocalizedContentPage>> LivePages = new();
    private AppToolbar? _toolbar;

    protected virtual bool ShowSharedToolbar => true;

    protected LocalizedContentPage()
    {
        RegisterLivePage(this);
        AppLayout.ApplyDirection(this);
        HandlerChanged += HandleHandlerChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        EnsureSharedToolbar();
        ApplyLanguageAndDirection();
    }

    protected abstract void ApplyLocalizedStrings();

    protected virtual Task RefreshPrivacyContentAsync() => Task.CompletedTask;

    internal async Task RefreshAfterPrivacyToggleAsync()
    {
        ApplyPageAndToolbarStrings();
        await RefreshPrivacyContentAsync();
    }

    internal virtual async Task RefreshAfterSyncAsync()
    {
        ApplyLanguageAndDirection();
        await RefreshPrivacyContentAsync();
    }

    private void EnsureSharedToolbar()
    {
        if (!ShowSharedToolbar || _toolbar != null || Content == null)
            return;

        var navigation = MauiProgram.AppServices?.GetService(
            typeof(AppToolbarNavigationService)) as AppToolbarNavigationService;
        if (navigation == null)
        {
            const string message =
                "Unable to add the shared app toolbar because AppToolbarNavigationService " +
                "could not be resolved from the app service provider.";
            Debug.WriteLine(message);
#if DEBUG
            throw new InvalidOperationException(message);
#else
            return;
#endif
        }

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

    private void HandleHandlerChanged(object? sender, EventArgs e)
    {
        if (_toolbar == null)
            EnsureSharedToolbar();
    }

    private void ApplyPageAndToolbarStrings()
    {
        ApplyLocalizedStrings();
        _toolbar?.ApplyLocalizedStrings();
    }

    internal void ApplyLanguageAndDirection()
    {
        AppLayout.ApplyDirection(this);
        ApplyPageAndToolbarStrings();
    }

    internal static void ApplyLanguageAndDirectionToLivePages()
    {
        List<LocalizedContentPage> pages = new();
        lock (LivePagesLock)
        {
            for (int index = LivePages.Count - 1; index >= 0; index--)
            {
                if (LivePages[index].TryGetTarget(out var page))
                    pages.Add(page);
                else
                    LivePages.RemoveAt(index);
            }
        }

        foreach (var page in pages)
            page.ApplyLanguageAndDirection();
    }

    private static void RegisterLivePage(LocalizedContentPage page)
    {
        lock (LivePagesLock)
        {
            for (int index = LivePages.Count - 1; index >= 0; index--)
            {
                if (!LivePages[index].TryGetTarget(out _))
                    LivePages.RemoveAt(index);
            }

            LivePages.Add(new WeakReference<LocalizedContentPage>(page));
        }
    }
}
