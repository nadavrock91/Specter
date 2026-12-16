using System.Diagnostics;
using Specter.Services;

namespace Specter.Views;

public abstract class LocalizedContentPage : ContentPage
{
    private static readonly object LivePagesLock = new();
    private static readonly List<WeakReference<LocalizedContentPage>> LivePages = new();
    private AppToolbar? _toolbar;
    private Label? _readOnlyNotice;
    private View? _pageContent;
    private readonly HashSet<Element> _watchedReadOnlyElements = new();
    private readonly Dictionary<VisualElement, bool> _readOnlyControls = new();

    protected virtual bool ShowSharedToolbar => true;
    protected virtual bool AllowButtonOnSecondary(Button button) => false;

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
        ApplyReadOnlyControls();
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
        _pageContent = pageContent;
        _readOnlyNotice = new Label
        {
            Text = AppStrings.ReadOnlyOnDevice,
            TextColor = Colors.Orange,
            Padding = new Thickness(12, 4),
            IsVisible = IsSecondary()
        };
        var host = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        host.Add(_toolbar, 0, 0);
        host.Add(_readOnlyNotice, 0, 1);
        host.Add(pageContent, 0, 2);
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
        if (_readOnlyNotice != null)
        {
            _readOnlyNotice.Text = AppStrings.ReadOnlyOnDevice;
            _readOnlyNotice.IsVisible = IsSecondary();
        }
        ApplyReadOnlyControls();
    }

    private static bool IsSecondary() =>
        (MauiProgram.AppServices?.GetService(typeof(DeviceModeService)) as DeviceModeService)?.IsReadOnly == true;

    private void ApplyReadOnlyControls()
    {
        if (this is LoginPage or SyncSettingsPage) return;
        if (IsSecondary()) Watch(Content);
        foreach (var (control, originalEnabled) in _readOnlyControls)
            control.IsEnabled = IsSecondary() ? false : originalEnabled;
    }

    private void Watch(Element? element)
    {
        if (element == null || element is AppToolbar || !IsSecondary()) return;
        bool firstVisit = _watchedReadOnlyElements.Add(element);
        if (firstVisit && element is Button button && !AllowButtonOnSecondary(button))
        {
            _readOnlyControls[button] = button.IsEnabled;
            button.IsEnabled = false;
            KeepDisabledWhileSecondary(button);
        }
        else if (firstVisit && element is Microsoft.Maui.Controls.Switch toggle)
        {
            _readOnlyControls[toggle] = toggle.IsEnabled;
            toggle.IsEnabled = false;
            KeepDisabledWhileSecondary(toggle);
        }
        else if (firstVisit && element is CheckBox check)
        {
            _readOnlyControls[check] = check.IsEnabled;
            check.IsEnabled = false;
            KeepDisabledWhileSecondary(check);
        }
        // Search and grouping inputs remain usable. Every database write is guarded
        // by the read-only SQLite connection even if a gesture opens an editor.
        if (firstVisit) element.ChildAdded += (_, args) => Watch(args.Element);
        foreach (var child in element.LogicalChildren) Watch(child);
    }

    private static void KeepDisabledWhileSecondary(VisualElement control) =>
        control.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(VisualElement.IsEnabled) &&
                IsSecondary() && control.IsEnabled)
                control.IsEnabled = false;
        };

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
