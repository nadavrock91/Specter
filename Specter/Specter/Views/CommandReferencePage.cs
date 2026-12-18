using System.Text;
using CommunityToolkit.Maui.Storage;
using Specter.Services;

namespace Specter.Views;

public sealed class CommandReferencePage : LocalizedContentPage
{
    private readonly SetupCommandsService _commands;
    private readonly Label _reference;
    private readonly Button _copy;
    private readonly Button _save;
    private bool _busy;
    private int _reloadVersion;

    public CommandReferencePage(SetupCommandsService commands)
    {
        _commands = commands;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _reference = new Label { TextColor = Colors.White, LineBreakMode = LineBreakMode.WordWrap };
        _copy = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
        _save = new Button { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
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
        _save.Clicked += async (_, _) =>
        {
            if (_busy) return;
            _busy = true;
            try
            {
                string markdown = await _commands.BuildReferenceAsync();
                await CommandReferenceFileSaver.SaveAsync(markdown);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine($"[Commands.Export] {exception}");
                if (exception is not OperationCanceledException)
                    await DisplayAlert(AppStrings.Error, AppStrings.CommandSaveFailed, AppStrings.Ok);
            }
            finally { _busy = false; }
        };
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24), Spacing = 12,
                Children = { _copy, _save, _reference }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.CommandReferenceTitle;
        _copy.Text = AppStrings.CommandCopy;
        _save.Text = AppStrings.CommandSave;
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

internal static class CommandReferenceFileSaver
{
    public static async Task SaveAsync(string markdown)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(markdown));
        var result = await FileSaver.Default.SaveAsync(AppStrings.CommandFileName, stream);
        result.EnsureSuccess();
    }
}
