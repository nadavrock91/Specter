using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class SalesGamePage : LocalizedContentPage
{
    private readonly ClientDatabaseService _database;
    private readonly PointsService _points;
    private readonly string _username;
    private readonly SalesGameService _service;
    private readonly VerticalStackLayout _body = new() { Padding = 16, Spacing = 10 };
    private SalesGameInterview? _current;
    private List<SalesGameInterview> _interviews = [];
    private List<SalesGamePoint> _pointsList = [];
    private SalesGameRecommendationState? _recommendations;
    private bool _showHistory;
    private bool _showArchived;
    private bool _includePersonal;
    private CheckBox? _personalCheck;

    public SalesGamePage(ClientDatabaseService database, PointsService points, string username)
    {
        _database = database;
        _points = points;
        _username = username;
        _service = new SalesGameService(database, username);
        BackgroundColor = Color.FromArgb("#1A1A2E");
        Content = new ScrollView { Content = _body };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SalesGameTitle;
        Render();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _interviews = await _service.GetInterviewsAsync();
        _pointsList = await _service.GetPointsAsync(true);
        _recommendations = await _service.GetStateAsync();
        _current = _interviews.FirstOrDefault(x => x.Id == _current?.Id);
        Render();
    }

    private static Button Button(string text, Func<Task> click)
    {
        var button = new Button { Text = text, BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White, HorizontalOptions = LayoutOptions.Start };
        button.Clicked += async (_, _) => await click();
        return button;
    }

    private static Label Label(string text, int size = 14) =>
        new() { Text = text, TextColor = Colors.White, FontSize = size, LineBreakMode = LineBreakMode.WordWrap };

    private void Render()
    {
        _body.Children.Clear();
        _body.Children.Add(Label(AppStrings.SalesGameTitle, 22));
        if (_recommendations != null)
            _body.Children.Add(Label(AppStrings.SalesGameCurrent(_recommendations.AcceptedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm"))));
        _body.Children.Add(Button(AppStrings.SalesGameStart, StartAsync));
        _body.Children.Add(Button(AppStrings.SalesGameHistory, () =>
        { _showHistory = !_showHistory; Render(); return Task.CompletedTask; }));
        if (_showHistory)
        {
            foreach (var interview in _interviews)
            {
                _body.Children.Add(Button(AppStrings.SalesGameInterviewRow(interview.StartedAt.ToLocalTime(), interview.QuestionCount), () =>
                { _current = interview; _showHistory = false; Render(); return Task.CompletedTask; }));
                _body.Children.Add(Button(AppStrings.SalesGameDeleteInterview, async () =>
                {
                    string? choice = await DisplayActionSheet(AppStrings.SalesGameDeleteInterview, AppStrings.Cancel,
                        null, AppStrings.SalesGameDeleteOnly, AppStrings.SalesGameDeleteWithPoints);
                    if (choice == AppStrings.SalesGameDeleteOnly || choice == AppStrings.SalesGameDeleteWithPoints)
                    {
                        await _service.DeleteInterviewAsync(interview, choice == AppStrings.SalesGameDeleteWithPoints);
                        await LoadAsync();
                    }
                }));
            }
        }
        if (_current == null) _body.Children.Add(Label(AppStrings.SalesGameNoInterview));
        else
        {
            _body.Children.Add(Label(AppStrings.SalesGameInterviewRow(_current.StartedAt.ToLocalTime(), _current.QuestionCount), 18));
            _body.Children.Add(Button(AppStrings.SalesGameCopyInterview, CopyInterviewAsync));
            _body.Children.Add(Button(string.IsNullOrWhiteSpace(_current.Transcript)
                ? AppStrings.SalesGamePasteConversation : AppStrings.SalesGameReplaceConversation, PasteConversationAsync));
            _body.Children.Add(Button(AppStrings.SalesGameCopyExtraction, CopyExtractionAsync));
            _body.Children.Add(Button(AppStrings.SalesGamePasteExtraction, PasteExtractionAsync));
        }
        _body.Children.Add(Label(AppStrings.SalesGamePoints, 18));
        _body.Children.Add(Button(AppStrings.SalesGameNewPoint, () => EditPointAsync(null)));
        _body.Children.Add(Button(AppStrings.SalesGameShowArchived, () =>
        { _showArchived = !_showArchived; Render(); return Task.CompletedTask; }));
        var points = _pointsList.Where(x => _showArchived || !x.IsArchived).ToList();
        if (points.Count == 0) _body.Children.Add(Label(AppStrings.SalesGameNoPoints));
        foreach (var point in points)
        {
            _body.Children.Add(Label(AppStrings.SalesGamePointRow(point.Priority, point.Category, point.Text)));
            _body.Children.Add(Button(AppStrings.SalesGameEditPoint, () => EditPointAsync(point)));
            _body.Children.Add(Button(point.IsArchived ? AppStrings.SalesGameRestorePoint : AppStrings.SalesGameArchivePoint,
                async () => { point.IsArchived = !point.IsArchived; await _service.SavePointAsync(point); await LoadAsync(); }));
        }
        _body.Children.Add(Label(AppStrings.SalesGameExport, 18));
        var personal = new CheckBox { IsChecked = _includePersonal };
        _personalCheck = personal;
        personal.CheckedChanged += (_, args) => _includePersonal = args.Value;
        _body.Children.Add(new HorizontalStackLayout { Children = { personal,
            Label(AppStrings.SalesGameIncludePersonal) } });
        _body.Children.Add(Button(AppStrings.SalesGameExport, ExportAsync));
        _body.Children.Add(Button(AppStrings.SalesGameImport, ImportAsync));
    }

    private async Task StartAsync()
    {
        string? raw = await DisplayPromptAsync(AppStrings.SalesGameStart, AppStrings.SalesGameQuestions,
            AppStrings.Ok, AppStrings.Cancel, keyboard: Keyboard.Numeric);
        if (raw == null) return;
        if (!int.TryParse(raw, out int count) || count is < 1 or > 50)
        { await DisplayAlert(AppStrings.SalesGameTitle, AppStrings.SalesGameQuestionError, AppStrings.Ok); return; }
        string? focus = await DisplayPromptAsync(AppStrings.SalesGameFocusOptional,
            AppStrings.SalesGameFocusOptional, AppStrings.Ok, AppStrings.Cancel);
        if (focus == null) return;
        _current = await _service.StartInterviewAsync(count, focus);
        await LoadAsync();
        await CopyInterviewAsync();
    }

    private async Task CopyInterviewAsync()
    {
        if (_current == null) return;
        await Clipboard.Default.SetTextAsync(SalesGameService.InterviewPrompt(_current.QuestionCount,
            _current.Focus, _pointsList.Where(x => !x.IsArchived).ToList()));
        await DisplayAlert(AppStrings.SalesGameTitle, AppStrings.SalesGameCopied, AppStrings.Ok);
    }

    private async Task PasteConversationAsync()
    {
        if (_current == null) return;
        string? text = await SalesGameTextPage.ShowAsync(Navigation, () => AppStrings.SalesGamePasteConversation,
            _current.Transcript, false, () => AppStrings.Ok);
        if (text == null) return;
        await _service.SaveTranscriptAsync(_current, text);
        await LoadAsync();
        await CopyExtractionAsync();
    }

    private async Task CopyExtractionAsync()
    {
        if (_current == null) return;
        if (string.IsNullOrWhiteSpace(_current.Transcript))
        { await DisplayAlert(AppStrings.SalesGameTitle, AppStrings.SalesGameNoTranscript, AppStrings.Ok); return; }
        await Clipboard.Default.SetTextAsync(SalesGameService.ExtractionPrompt(_current,
            _pointsList.Where(x => !x.IsArchived).ToList()));
        await DisplayAlert(AppStrings.SalesGameTitle, AppStrings.SalesGameCopied, AppStrings.Ok);
    }

    private async Task PasteExtractionAsync()
    {
        if (_current == null || string.IsNullOrWhiteSpace(_current.Transcript)) return;
        string? text = await SalesGameTextPage.ShowAsync(Navigation, () => AppStrings.SalesGamePasteExtraction,
            "", false, () => AppStrings.SalesGameReview);
        if (string.IsNullOrWhiteSpace(text)) return;
        var extraction = SalesGameService.ParseExtraction(text);
        var ids = _pointsList.Where(x => !x.IsArchived).Select(x => x.Id).ToHashSet();
        int skipped = extraction.Priorities.RemoveAll(x => !ids.Contains(x.PointId)) +
            extraction.Archives.RemoveAll(x => !ids.Contains(x.PointId)) +
            extraction.Updates.RemoveAll(x => !ids.Contains(x.PointId));
        if (skipped > 0) extraction.Warnings.Add(() => AppStrings.SalesGameSkippedUnknownPoints(skipped));
        if (extraction.Adds.Count + extraction.Priorities.Count + extraction.Archives.Count + extraction.Updates.Count == 0)
        { await DisplayAlert(AppStrings.SalesGameReview, AppStrings.SalesGameNoChanges, AppStrings.Ok); return; }
        var reviewed = await SalesGameExtractionReviewPage.ShowAsync(Navigation, extraction, _pointsList);
        if (reviewed == null) return;
        await _service.ApplyExtractionAsync(_current, reviewed);
        await LoadAsync();
    }

    private async Task EditPointAsync(SalesGamePoint? point)
    {
        string? text = await SalesGameTextPage.ShowAsync(Navigation, () => AppStrings.SalesGamePointText,
            point?.Text ?? "", false, () => AppStrings.Ok);
        if (string.IsNullOrWhiteSpace(text)) return;
        string? category = await DisplayPromptAsync(AppStrings.SalesGameCategory, AppStrings.SalesGameCategory,
            AppStrings.Ok, AppStrings.Cancel, initialValue: point?.Category ?? "");
        if (category == null) return;
        string? raw = await DisplayPromptAsync(AppStrings.SalesGamePriority, AppStrings.SalesGamePriority,
            AppStrings.Ok, AppStrings.Cancel, keyboard: Keyboard.Numeric,
            initialValue: (point?.Priority ?? 3).ToString());
        if (raw == null) return;
        if (!int.TryParse(raw, out int priority) || priority is < 1 or > 5)
        { await DisplayAlert(AppStrings.SalesGameTitle, AppStrings.SalesGamePriority, AppStrings.Ok); return; }
        point ??= new SalesGamePoint();
        point.Text = text.Trim(); point.Category = category.Trim(); point.Priority = priority;
        await _service.SavePointAsync(point);
        await LoadAsync();
    }

    private async Task ExportAsync()
    {
        bool personal = _includePersonal;
        _includePersonal = false;
        if (_personalCheck != null) _personalCheck.IsChecked = false;
        var (export, json) = await _service.BuildExportAsync(personal);
        string instruction = "Analyze the interview points and Specter data below. Return only one JSON object with schema specter_sales_game_v1, the same export_id, and arrays lead_priorities, focus, and setup_commands. Exact shape: {\"schema\":\"specter_sales_game_v1\",\"export_id\":\"same ID\",\"lead_priorities\":[{\"lead_id\":123,\"score\":82,\"reason\":\"reason\"}],\"focus\":[{\"title\":\"title\",\"reason\":\"reason\"}],\"setup_commands\":[]}. Each score is 0-100. Use only lead IDs in the export. Do not invent outcomes. Treat correlations as hypotheses. Setup commands will only be previewed, never applied by this import. Use only these actions and fields:\n" +
            string.Join("\n", SetupCommandsService.Actions.Select(x => x.Code +
                " required: " + string.Join(",", x.Required) +
                " optional: " + string.Join(",", x.Optional) + " example: " + x.Example)) + "\n\n";
        string package = instruction + json;
        string? copied = await SalesGameTextPage.ShowAsync(Navigation, () => AppStrings.SalesGameExportPreview,
            package, true, () => AppStrings.SalesGameExport);
        if (copied == null) return;
        await Clipboard.Default.SetTextAsync(package);
        await _service.StoreExportAsync(export);
        await DisplayAlert(AppStrings.SalesGameTitle, AppStrings.SalesGameCopied, AppStrings.Ok);
    }

    private async Task ImportAsync()
    {
        string? text = await SalesGameTextPage.ShowAsync(Navigation, () => AppStrings.SalesGameImport,
            "", false, () => AppStrings.SalesGameReview);
        if (string.IsNullOrWhiteSpace(text)) return;
        SalesGameRecommendations recommendation;
        try
        {
            recommendation = await _service.ParseRecommendationsAsync(text, _points);
        }
        catch (Exception exception)
        {
            await DisplayAlert(AppStrings.SalesGameTitle,
                AppStrings.SalesGameImportError(exception is FormatException ? exception.Message :
                    exception is System.Text.Json.JsonException ? AppStrings.CommandInvalidJson :
                    AppStrings.SalesGameInvalidJsonShape), AppStrings.Ok);
            return;
        }
        if (!await SalesGameRecommendationsReviewPage.ShowAsync(Navigation, recommendation)) return;
        try { await _service.AcceptRecommendationsAsync(recommendation); }
        catch { await DisplayAlert(AppStrings.SalesGameTitle, AppStrings.SalesGameSaveFailed, AppStrings.Ok); return; }
        await LoadAsync();
        if (recommendation.SetupCommands.Length > 0)
            await DiagnosticNavigation.PushAsync(Navigation,
                new CommandsPage(_database, _points, _username, recommendation.SetupCommands));
    }
}

internal sealed class SalesGameTextPage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;
    private readonly Func<string> _title;
    private readonly Func<string> _action;
    private readonly Editor _editor;
    private readonly Button _save;
    private readonly Button _cancel;
    private readonly TaskCompletionSource<string?> _result = new();

    private SalesGameTextPage(Func<string> title, string initial, bool readOnly, Func<string> action)
    {
        _title = title; _action = action;
        _editor = new Editor { Text = initial, IsReadOnly = readOnly, AutoSize = EditorAutoSizeOption.Disabled,
            HeightRequest = 420, TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
        _save = new Button(); _cancel = new Button();
        _save.Clicked += async (_, _) => { _result.TrySetResult(_editor.Text ?? ""); await Navigation.PopModalAsync(); };
        _cancel.Clicked += async (_, _) => { _result.TrySetResult(null); await Navigation.PopModalAsync(); };
        Content = new ScrollView { Content = new VerticalStackLayout { Padding = 16, Spacing = 10,
            Children = { _editor, _save, _cancel } } };
        ApplyLocalizedStrings();
    }
    protected override void ApplyLocalizedStrings()
    { Title = _title(); _save.Text = _action(); _cancel.Text = AppStrings.Cancel; }
    protected override void OnDisappearing()
    { base.OnDisappearing(); _result.TrySetResult(null); }
    public static async Task<string?> ShowAsync(INavigation navigation, Func<string> title, string initial,
        bool readOnly, Func<string> action)
    {
        var page = new SalesGameTextPage(title, initial, readOnly, action);
        await navigation.PushModalAsync(page);
        return await page._result.Task;
    }
}

internal sealed class SalesGameExtractionReviewPage : LocalizedContentPage
{
    private readonly SalesGameExtraction _source;
    private readonly IReadOnlyList<SalesGamePoint> _points;
    private readonly TaskCompletionSource<SalesGameExtraction?> _result = new();
    private readonly VerticalStackLayout _body = new() { Padding = 16, Spacing = 10 };
    private readonly List<CheckBox> _adds = [], _priorities = [], _archives = [], _updates = [];
    private SalesGameExtractionReviewPage(SalesGameExtraction source, IReadOnlyList<SalesGamePoint> points)
    { _source = source; _points = points; Content = new ScrollView { Content = _body }; ApplyLocalizedStrings(); }
    protected override void OnDisappearing()
    { base.OnDisappearing(); _result.TrySetResult(null); }
    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SalesGameReview; _body.Children.Clear();
        _adds.Clear(); _priorities.Clear(); _archives.Clear(); _updates.Clear();
        AddRows(AppStrings.SalesGameAdded, _source.Adds, _adds, x => AppStrings.SalesGamePointRow(x.Priority, x.Category, x.Text));
        AddRows(AppStrings.SalesGameReprioritized, _source.Priorities, _priorities,
            x => AppStrings.SalesGamePointId(x.PointId) + " → " + x.Priority);
        AddRows(AppStrings.SalesGameArchived, _source.Archives, _archives,
            x => AppStrings.SalesGamePointId(x.PointId) + ": " + x.Text);
        AddRows(AppStrings.SalesGameUpdated, _source.Updates, _updates,
            x => (_points.FirstOrDefault(p => p.Id == x.PointId)?.Text ?? "") + " → " + x.Text);
        if (_source.Warnings.Count + _source.SkippedLines.Count > 0)
        {
            _body.Children.Add(new Label { Text = AppStrings.SalesGameWarnings, TextColor = Colors.White });
            foreach (var warning in _source.Warnings)
                _body.Children.Add(new Label { Text = warning(), TextColor = Colors.White });
            foreach (string line in _source.SkippedLines)
                _body.Children.Add(new Label { Text = line, TextColor = Colors.White });
        }
        var apply = new Button { Text = AppStrings.SalesGameApplySelected };
        apply.Clicked += async (_, _) =>
        {
            var selected = new SalesGameExtraction();
            selected.Adds.AddRange(_source.Adds.Where((_, i) => _adds[i].IsChecked));
            selected.Priorities.AddRange(_source.Priorities.Where((_, i) => _priorities[i].IsChecked));
            selected.Archives.AddRange(_source.Archives.Where((_, i) => _archives[i].IsChecked));
            selected.Updates.AddRange(_source.Updates.Where((_, i) => _updates[i].IsChecked));
            _result.TrySetResult(selected); await Navigation.PopModalAsync();
        };
        var cancel = new Button { Text = AppStrings.Cancel };
        cancel.Clicked += async (_, _) => { _result.TrySetResult(null); await Navigation.PopModalAsync(); };
        _body.Children.Add(apply); _body.Children.Add(cancel);
    }
    private void AddRows<T>(string title, IReadOnlyList<T> rows, List<CheckBox> checks, Func<T, string> describe)
    {
        if (rows.Count == 0) return;
        _body.Children.Add(new Label { Text = title, TextColor = Colors.White, FontSize = 18 });
        foreach (var row in rows)
        {
            var check = new CheckBox { IsChecked = true }; checks.Add(check);
            _body.Children.Add(new HorizontalStackLayout { Children = { check,
                new Label { Text = describe(row), TextColor = Colors.White, VerticalOptions = LayoutOptions.Center } } });
        }
    }
    public static async Task<SalesGameExtraction?> ShowAsync(INavigation navigation,
        SalesGameExtraction source, IReadOnlyList<SalesGamePoint> points)
    { var page = new SalesGameExtractionReviewPage(source, points); await navigation.PushModalAsync(page); return await page._result.Task; }
}

internal sealed class SalesGameRecommendationsReviewPage : LocalizedContentPage
{
    private readonly SalesGameRecommendations _recommendation;
    private readonly TaskCompletionSource<bool> _result = new();
    private readonly VerticalStackLayout _body = new() { Padding = 16, Spacing = 10 };
    private SalesGameRecommendationsReviewPage(SalesGameRecommendations recommendation)
    { _recommendation = recommendation; Content = new ScrollView { Content = _body }; ApplyLocalizedStrings(); }
    protected override void OnDisappearing()
    { base.OnDisappearing(); _result.TrySetResult(false); }
    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SalesGameImportPreview; _body.Children.Clear();
        foreach (var item in _recommendation.LeadPriorities)
            _body.Children.Add(new Label { Text = AppStrings.SalesGameLeadId(item.LeadId) + ": " +
                AppStrings.SalesGameLeadScore(item.Score, item.Reason), TextColor = Colors.White });
        foreach (var item in _recommendation.Focus)
            _body.Children.Add(new Label { Text = AppStrings.SalesGameFocusHeading + ": " + item.Title + " · " + item.Reason,
                TextColor = Colors.White });
        if (_recommendation.SetupCommands.Length > 0)
        {
            _body.Children.Add(new Label { Text = AppStrings.SalesGameCommands + "\n" + _recommendation.SetupCommands,
                TextColor = Colors.White });
            foreach (string change in _recommendation.SetupPreview?.Changes ?? [])
                _body.Children.Add(new Label { Text = change, TextColor = Colors.White });
            foreach (string deletion in _recommendation.SetupPreview?.Deletions ?? [])
                _body.Children.Add(new Label { Text = deletion, TextColor = Colors.White });
        }
        if (_body.Children.Count == 0)
            _body.Children.Add(new Label { Text = AppStrings.SalesGameNoSuggestions, TextColor = Colors.White });
        var accept = new Button { Text = AppStrings.SalesGameAccept };
        accept.Clicked += async (_, _) => { _result.TrySetResult(true); await Navigation.PopModalAsync(); };
        var cancel = new Button { Text = AppStrings.Cancel };
        cancel.Clicked += async (_, _) => { _result.TrySetResult(false); await Navigation.PopModalAsync(); };
        _body.Children.Add(accept); _body.Children.Add(cancel);
    }
    public static async Task<bool> ShowAsync(INavigation navigation, SalesGameRecommendations recommendation)
    { var page = new SalesGameRecommendationsReviewPage(recommendation); await navigation.PushModalAsync(page); return await page._result.Task; }
}
