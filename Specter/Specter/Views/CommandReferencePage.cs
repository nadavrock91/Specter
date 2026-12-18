using Specter.Services;

namespace Specter.Views;

public sealed class CommandReferencePage : LocalizedContentPage
{
    private readonly SetupCommandsService _commands;
    private readonly Label _reference;
    private readonly Button _copy;
    private bool _busy;
    private int _reloadVersion;

    public CommandReferencePage(SetupCommandsService commands)
    {
        _commands = commands;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _reference = new Label { TextColor = Colors.White, LineBreakMode = LineBreakMode.WordWrap };
        _copy = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
        _copy.Clicked += async (_, _) =>
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await Clipboard.Default.SetTextAsync(await _commands.BuildReferenceAsync());
                await DisplayAlert(AppStrings.CommandReferenceTitle, AppStrings.CommandCopied, AppStrings.Ok);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine($"[Commands.Copy] {exception}");
                await DisplayAlert(AppStrings.Error, AppStrings.CommandReferenceFailed, AppStrings.Ok);
            }
            finally { _busy = false; }
        };
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24), Spacing = 12,
                Children = { _copy, _reference }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await ReloadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.CommandReferenceTitle;
        _copy.Text = AppStrings.CommandCopy;
        _ = ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        int version = ++_reloadVersion;
        try
        {
            string content = await _commands.BuildReferenceAsync();
            if (version == _reloadVersion) _reference.Text = content;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Commands.Reference] {exception}");
            _reference.Text = AppStrings.CommandReferenceFailed;
        }
    }
}
