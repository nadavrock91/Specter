using Specter.Services;
using Microsoft.Maui.Layouts;

namespace Specter.Views;

public sealed class CommandsPage : LocalizedContentPage
{
    private readonly SetupCommandsService _commands;
    private readonly Editor _input;
    private readonly Button _previewButton;
    private readonly Button _applyButton;
    private readonly Button _referenceButton;
    private readonly Label _result;
    private SetupCommandPreview? _preview;
    private bool _busy;
    private readonly bool _flagNonRewardRules;
    private bool _initialPreviewDone;

    public CommandsPage(ClientDatabaseService database, PointsService points, string username,
        string? initialText = null, bool flagNonRewardRules = false)
    {
        _flagNonRewardRules = flagNonRewardRules;
        _commands = new SetupCommandsService(database, points, username);
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _input = new Editor
        {
            HeightRequest = 290,
            AutoSize = EditorAutoSizeOption.Disabled,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            PlaceholderColor = Color.FromArgb("#AAAAAA")
        };
        _input.TextChanged += (_, _) => { _preview = null; _applyButton.IsEnabled = false; };
        _input.Text = initialText;
        _previewButton = Button(AppStrings.CommandPreview);
        _applyButton = Button(AppStrings.CommandApply);
        _referenceButton = Button(AppStrings.CommandReferenceOpen);
        _applyButton.IsEnabled = false;
        _previewButton.Clicked += async (_, _) => await PreviewAsync();
        _applyButton.Clicked += async (_, _) => await ApplyAsync();
        _referenceButton.Clicked += async (_, _) =>
            await DiagnosticNavigation.PushAsync(Navigation, new CommandReferencePage(_commands));
        _result = new Label { TextColor = Colors.White, LineBreakMode = LineBreakMode.WordWrap };
        var buttons = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap };
        buttons.Children.Add(_previewButton);
        buttons.Children.Add(_applyButton);
        buttons.Children.Add(_referenceButton);
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24), Spacing = 12,
                Children = { _input, buttons, _result }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_flagNonRewardRules || _initialPreviewDone || !await WaitForAppearingNavigationAsync()) return;
        _initialPreviewDone = true;
        await PreviewAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.CommandsTitle;
        _input.Placeholder = AppStrings.CommandInput;
        _previewButton.Text = AppStrings.CommandPreview;
        _applyButton.Text = AppStrings.CommandApply;
        _referenceButton.Text = AppStrings.CommandReferenceOpen;
        ShowPreview();
        if (_preview != null && !_busy)
            _ = PreviewAsync();
    }

    private static Button Button(string text) => new()
    {
        Text = text, BackgroundColor = Color.FromArgb("#1565C0"),
        TextColor = Colors.White, Margin = new Thickness(0, 0, 8, 8)
    };

    private async Task PreviewAsync()
    {
        if (_busy) return;
        _busy = true; SetEnabled(false);
        try
        {
            _preview = await _commands.PreviewAsync(_input.Text ?? "", _flagNonRewardRules);
            ShowPreview();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Commands.Preview] {exception}");
            _preview = null;
            _result.Text = AppStrings.CommandOperationFailed;
        }
        finally { _busy = false; SetEnabled(true); }
    }

    private async Task ApplyAsync()
    {
        if (_busy || _preview?.IsValid != true) return;
        _busy = true; SetEnabled(false);
        try
        {
            if (_preview.Deletions.Count > 0 && !await DisplayAlert(
                AppStrings.CommandDeletions,
                AppStrings.CommandConfirmDeletions + Environment.NewLine +
                    string.Join(Environment.NewLine, _preview.Deletions),
                AppStrings.CommandApply, AppStrings.Cancel)) return;
            await _commands.ApplyAsync(_preview, _input.Text ?? "");
            _preview = null;
            await RefreshSetupOnLivePagesAsync();
            await DisplayAlert(AppStrings.CommandsTitle, AppStrings.CommandApplied, AppStrings.Ok);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[Commands.Apply] {exception}");
            _preview = null;
            _result.Text = exception is InvalidOperationException
                ? exception.Message : AppStrings.CommandOperationFailed;
        }
        finally { _busy = false; SetEnabled(true); }
    }

    private void SetEnabled(bool enabled)
    {
        _previewButton.IsEnabled = enabled;
        _referenceButton.IsEnabled = enabled;
        _applyButton.IsEnabled = enabled && _preview?.IsValid == true;
    }

    private void ShowPreview()
    {
        if (_preview == null) { _result.Text = ""; return; }
        var sections = new List<string>();
        if (_preview.Changes.Count > 0)
            sections.Add(AppStrings.CommandChanges + Environment.NewLine + string.Join(Environment.NewLine, _preview.Changes));
        if (_preview.Deletions.Count > 0)
            sections.Add(AppStrings.CommandDeletions + Environment.NewLine + string.Join(Environment.NewLine, _preview.Deletions));
        if (_preview.Warnings.Count > 0)
            sections.Add(AppStrings.RewardDiscussionWarnings + Environment.NewLine +
                string.Join(Environment.NewLine, _preview.Warnings));
        if (_preview.Errors.Count > 0)
            sections.Add(AppStrings.CommandErrors + Environment.NewLine +
                string.Join(Environment.NewLine, _preview.Errors) + Environment.NewLine +
                AppStrings.CommandNoChangesApplied);
        _result.Text = string.Join(Environment.NewLine + Environment.NewLine, sections);
        _applyButton.IsEnabled = !_busy && _preview.IsValid;
    }
}
