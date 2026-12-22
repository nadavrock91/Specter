using Specter.Models;
using Specter.Services;
using Microsoft.Maui.Layouts;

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
        _current = _interviews.FirstOrDefault(x => x.Id == _current?.Id) ?? _interviews.FirstOrDefault();
        Render();
    }

    private static Button Button(string text, Func<Task> click, bool highlighted = false)
    {
        var button = new Button { Text = text,
            BackgroundColor = Color.FromArgb(highlighted ? "#2E7D32" : "#1565C0"),
            TextColor = Colors.White, HorizontalOptions = LayoutOptions.Start,
            FontSize = 13, HeightRequest = 38, MinimumHeightRequest = 0,
            Padding = new Thickness(10, 4), Margin = new Thickness(0, 0, 6, 6) };
        button.Clicked += async (_, _) => await click();
        return button;
    }

    private static Label Label(string text, int size = 14) =>
        new() { Text = text, TextColor = Colors.White, FontSize = size, LineBreakMode = LineBreakMode.WordWrap };

    private static FlexLayout Actions(params Button[] buttons)
    {
        var row = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center };
        foreach (var button in buttons) row.Children.Add(button);
        return row;
    }

    private static Frame Card(View content) => new()
    {
        BackgroundColor = Color.FromArgb("#24243A"), BorderColor = Color.FromArgb("#424242"),
        CornerRadius = 10, Padding = new Thickness(12), HasShadow = false, Content = content
    };

    private void Render()
    {
        _body.Children.Clear();
        var interviewCard = new VerticalStackLayout { Spacing = 8 };
        interviewCard.Children.Add(Label(AppStrings.SalesGameInterviewHeading, 18));
        interviewCard.Children.Add(Label(_current == null ? AppStrings.SalesGameNoInterview :
            AppStrings.SalesGameInterviewStatus(_current.StartedAt.ToLocalTime(),
                _current.QuestionCount, !string.IsNullOrWhiteSpace(_current.Transcript),
                _current.ExtractionApplied, _current.Id == _interviews.FirstOrDefault()?.Id)));
        bool hasInterview = _current != null;
        bool hasTranscript = hasInterview && !string.IsNullOrWhiteSpace(_current!.Transcript);
        var start = Button(AppStrings.SalesGameNewInterview, StartAsync, !hasInterview || _current!.ExtractionApplied);
        var copyInterview = Button(AppStrings.SalesGameCopyInterview, CopyInterviewAsync);
        copyInterview.IsEnabled = hasInterview;
        var pasteConversation = Button(AppStrings.SalesGamePasteConversation, PasteConversationAsync,
            hasInterview && !hasTranscript);
        pasteConversation.IsEnabled = hasInterview;
        var copyExtraction = Button(AppStrings.SalesGameCopyExtraction, CopyExtractionAsync);
        copyExtraction.IsEnabled = hasTranscript;
        var pasteExtraction = Button(AppStrings.SalesGamePasteExtraction, PasteExtractionAsync,
            hasTranscript && !_current!.ExtractionApplied);
        pasteExtraction.IsEnabled = hasTranscript;
        var history = Button(AppStrings.SalesGameHistory, () =>
        { _showHistory = !_showHistory; Render(); return Task.CompletedTask; });
        history.IsEnabled = _interviews.Count > 0;
        interviewCard.Children.Add(Actions(start, copyInterview, pasteConversation,
            copyExtraction, pasteExtraction, history));
        if (_showHistory)
        {
            foreach (var interview in _interviews)
            {
                var open = Button(AppStrings.SalesGameInterviewRow(interview.StartedAt.ToLocalTime(), interview.QuestionCount), () =>
                { _current = interview; _showHistory = false; Render(); return Task.CompletedTask; });
                var delete = Button(AppStrings.SalesGameDeleteInterview, async () =>
                {
                    string? choice = await DisplayActionSheet(AppStrings.SalesGameDeleteInterview, AppStrings.Cancel,
                        null, AppStrings.SalesGameDeleteOnly, AppStrings.SalesGameDeleteWithPoints);
                    if (choice == AppStrings.SalesGameDeleteOnly || choice == AppStrings.SalesGameDeleteWithPoints)
                    {
                        await _service.DeleteInterviewAsync(interview, choice == AppStrings.SalesGameDeleteWithPoints);
                        await LoadAsync();
                    }
                });
                interviewCard.Children.Add(Actions(open, delete));
            }
        }
        _body.Children.Add(Card(interviewCard));

        var pointsCard = new VerticalStackLayout { Spacing = 8 };
        var showArchived = Button(AppStrings.SalesGameShowArchived, () =>
        { _showArchived = !_showArchived; Render(); return Task.CompletedTask; });
        showArchived.BackgroundColor = Color.FromArgb(_showArchived ? "#2E7D32" : "#1565C0");
        var pointsHeader = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center };
        pointsHeader.Children.Add(Label(AppStrings.SalesGamePoints, 18));
        pointsHeader.Children.Add(Button(AppStrings.SalesGameNewPoint, () => EditPointAsync(null)));
        pointsHeader.Children.Add(showArchived);
        pointsCard.Children.Add(pointsHeader);
        var points = _pointsList.Where(x => _showArchived || !x.IsArchived)
            .OrderByDescending(x => x.Priority).ThenBy(x => x.Category, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.Text, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (points.Count == 0) pointsCard.Children.Add(Label(AppStrings.SalesGameNoPoints));
        foreach (var point in points)
        {
            var text = Label(AppStrings.SalesGameCategoryText(point.Category, point.Text));
            var badge = Label(AppStrings.SalesGamePriorityBadge(point.Priority), 12);
            badge.FontAttributes = FontAttributes.Bold;
            badge.BackgroundColor = Color.FromArgb("#1565C0");
            badge.Padding = new Thickness(6, 3);
            badge.VerticalOptions = LayoutOptions.Start;
            var main = new Grid { ColumnSpacing = 8, ColumnDefinitions =
                { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
            main.Add(badge, 0, 0);
            main.Add(text, 1, 0);
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await EditPointAsync(point);
            main.GestureRecognizers.Add(tap);
            var archive = Button(point.IsArchived ? AppStrings.SalesGameRestorePoint : AppStrings.SalesGameArchivePoint,
                async () => { point.IsArchived = !point.IsArchived; await _service.SavePointAsync(point); await LoadAsync(); });
            archive.FontSize = 11;
            archive.BackgroundColor = Color.FromArgb("#424252");
            var row = new Grid { ColumnSpacing = 6, ColumnDefinitions =
                { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            row.Add(main, 0, 0);
            row.Add(archive, 1, 0);
            pointsCard.Children.Add(row);
        }
        _body.Children.Add(Card(pointsCard));

        var recommendationCard = new VerticalStackLayout { Spacing = 8 };
        recommendationCard.Children.Add(Label(AppStrings.SalesGameRecommendationsHeading, 18));
        var personal = new CheckBox { IsChecked = _includePersonal };
        _personalCheck = personal;
        personal.CheckedChanged += (_, args) => _includePersonal = args.Value;
        var personalRow = new Grid { ColumnSpacing = 8, ColumnDefinitions =
            { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
        personalRow.Add(personal, 0, 0);
        personalRow.Add(Label(AppStrings.SalesGameIncludePersonal), 1, 0);
        recommendationCard.Children.Add(personalRow);
        recommendationCard.Children.Add(Actions(Button(AppStrings.SalesGameExport, ExportAsync),
            Button(AppStrings.SalesGameImport, ImportAsync)));
        recommendationCard.Children.Add(Label(_recommendations == null
            ? AppStrings.SalesGameNoRecommendations
            : AppStrings.SalesGameCurrent(_recommendations.AcceptedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm"))));
        _body.Children.Add(Card(recommendationCard));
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
        try
        {
            if (_current == null)
            {
                await DisplayAlert(AppStrings.SalesGameReview, AppStrings.SalesGameNoInterview,
                    AppStrings.Ok);
                return;
            }
            if (string.IsNullOrWhiteSpace(_current.Transcript))
            {
                await DisplayAlert(AppStrings.SalesGameReview, AppStrings.SalesGameNoTranscript,
                    AppStrings.Ok);
                return;
            }
            string? text = await SalesGameTextPage.ShowAsync(Navigation,
                () => AppStrings.SalesGamePasteExtraction, "", false,
                () => AppStrings.SalesGameReview);
            if (text == null)
            {
                DiagnosticLog.Write("SalesGame extraction paste canceled");
                return;
            }
            var extraction = SalesGameService.ParseExtraction(text);
            var ids = _pointsList.Where(x => !x.IsArchived).Select(x => x.Id).ToHashSet();
            int outOfScope = extraction.Priorities.RemoveAll(x => !ids.Contains(x.PointId)) +
                extraction.Archives.RemoveAll(x => !ids.Contains(x.PointId)) +
                extraction.Updates.RemoveAll(x => !ids.Contains(x.PointId));
            if (outOfScope > 0)
                extraction.Warnings.Add(() => AppStrings.SalesGameSkippedUnknownPoints(outOfScope));
            int recognized = extraction.Adds.Count + extraction.Priorities.Count +
                extraction.Archives.Count + extraction.Updates.Count;
            DiagnosticLog.Write($"SalesGame extraction parsed interview={_current.Id} recognized={recognized} " +
                $"adds={extraction.Adds.Count} priorities={extraction.Priorities.Count} " +
                $"archives={extraction.Archives.Count} updates={extraction.Updates.Count} " +
                $"skipped={extraction.SkippedLines.Count} warnings={extraction.Warnings.Count} outOfScope={outOfScope}");
            if (recognized == 0)
            {
                string details = string.Join("\n", extraction.Warnings.Select(warning => warning())
                    .Concat(extraction.SkippedLines));
                await DisplayAlert(AppStrings.SalesGameReview,
                    AppStrings.SalesGameNoChanges + (details.Length == 0 ? "" :
                        "\n\n" + AppStrings.SalesGameWarnings + "\n" + details), AppStrings.Ok);
                return;
            }
            DiagnosticLog.Write($"SalesGame extraction review opening interview={_current.Id} " +
                DiagnosticLog.StackState(Navigation));
            var reviewed = await SalesGameExtractionReviewPage.ShowAsync(Navigation, extraction, _pointsList);
            if (reviewed == null)
            {
                DiagnosticLog.Write($"SalesGame extraction review canceled interview={_current.Id}");
                return;
            }
            DiagnosticLog.Write($"SalesGame extraction apply starting interview={_current.Id} " +
                $"adds={reviewed.Adds.Count} priorities={reviewed.Priorities.Count} " +
                $"archives={reviewed.Archives.Count} updates={reviewed.Updates.Count}");
            await _service.ApplyExtractionAsync(_current, reviewed);
            DiagnosticLog.Write($"SalesGame extraction apply completed interview={_current.Id}");
            await LoadAsync();
        }
        catch (Exception exception)
        {
            DiagnosticLog.Fatal("SalesGame extraction failed", exception);
            await DisplayAlert(AppStrings.SalesGameReview,
                AppStrings.SalesGameExtractionError(exception.Message), AppStrings.Ok);
        }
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

internal abstract class SalesGameResultPage<T> : LocalizedContentPage
{
    private readonly TaskCompletionSource<T> _result =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _closing;
    protected Task<T> Result => _result.Task;

    protected SalesGameResultPage() => BackgroundColor = Color.FromArgb("#1A1A2E");

    protected static Label ReviewHeading(string text, double size = 24) => new()
    {
        Text = text, TextColor = Colors.White, FontSize = size, FontAttributes = FontAttributes.Bold,
        LineBreakMode = LineBreakMode.WordWrap
    };

    protected static Label ReviewText(string text) => new()
    {
        Text = text, TextColor = Colors.White, LineBreakMode = LineBreakMode.WordWrap
    };

    protected static Grid ReviewChoice(CheckBox check, string text)
    {
        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star } },
            ColumnSpacing = 8, HorizontalOptions = LayoutOptions.Fill
        };
        row.Add(check, 0, 0);
        row.Add(new Label
        {
            Text = text, TextColor = Colors.White, LineBreakMode = LineBreakMode.WordWrap,
            VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Fill
        }, 1, 0);
        return row;
    }

    protected async Task CompleteAsync(T value)
    {
        if (_closing) return;
        _closing = true;
        try
        {
            await DiagnosticNavigation.PopModalAsync(Navigation);
            _result.TrySetResult(value);
        }
        catch (Exception exception)
        {
            DiagnosticLog.Fatal("SalesGame modal close failed", exception,
                DiagnosticLog.PageName(this));
            _result.TrySetException(exception);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (!_closing) _result.TrySetResult(default!);
    }
}

internal sealed class SalesGameTextPage : SalesGameResultPage<string?>
{
    protected override bool ShowSharedToolbar => false;
    private readonly Func<string> _title;
    private readonly Func<string> _action;
    private readonly Editor _editor;
    private readonly Button _save;
    private readonly Button _cancel;

    private SalesGameTextPage(Func<string> title, string initial, bool readOnly, Func<string> action)
    {
        _title = title; _action = action;
        _editor = new Editor { Text = initial, IsReadOnly = readOnly, AutoSize = EditorAutoSizeOption.Disabled,
            HeightRequest = 420, TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
        _save = new Button(); _cancel = new Button();
        _save.Clicked += async (_, _) => await CompleteAsync(_editor.Text ?? "");
        _cancel.Clicked += async (_, _) => await CompleteAsync(null);
        Content = new ScrollView { Content = new VerticalStackLayout { Padding = 16, Spacing = 10,
            Children = { _editor, _save, _cancel } } };
        ApplyLocalizedStrings();
    }
    protected override void ApplyLocalizedStrings()
    { Title = _title(); _save.Text = _action(); _cancel.Text = AppStrings.Cancel; }
    public static async Task<string?> ShowAsync(INavigation navigation, Func<string> title, string initial,
        bool readOnly, Func<string> action)
    {
        var page = new SalesGameTextPage(title, initial, readOnly, action);
        await DiagnosticNavigation.PushModalAsync(navigation, page);
        return await page.Result;
    }
}

internal sealed class SalesGameExtractionReviewPage : SalesGameResultPage<SalesGameExtraction?>
{
    private readonly SalesGameExtraction _source;
    private readonly IReadOnlyList<SalesGamePoint> _points;
    private readonly VerticalStackLayout _body = new() { Padding = 16, Spacing = 10 };
    private readonly List<CheckBox> _adds = [], _priorities = [], _archives = [], _updates = [];
    private SalesGameExtractionReviewPage(SalesGameExtraction source, IReadOnlyList<SalesGamePoint> points)
    { _source = source; _points = points; Content = new ScrollView { Content = _body }; ApplyLocalizedStrings(); }
    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SalesGameReviewTitle; _body.Children.Clear();
        _adds.Clear(); _priorities.Clear(); _archives.Clear(); _updates.Clear();
        _body.Children.Add(ReviewHeading(Title));
        if (_source.Warnings.Count + _source.SkippedLines.Count > 0)
        {
            _body.Children.Add(ReviewHeading(AppStrings.SalesGameWarnings, 18));
            foreach (var warning in _source.Warnings)
                _body.Children.Add(ReviewText(warning()));
            foreach (string line in _source.SkippedLines)
                _body.Children.Add(ReviewText(line));
        }
        AddRows(AppStrings.SalesGameAdded, _source.Adds, _adds,
            x => AppStrings.SalesGameAddReview(x.Priority, x.Category, x.Text));
        AddRows(AppStrings.SalesGameReprioritized, _source.Priorities, _priorities,
            x => AppStrings.SalesGamePriorityReview(PointText(x.PointId),
                _points.FirstOrDefault(point => point.Id == x.PointId)?.Priority ?? 0, x.Priority));
        AddRows(AppStrings.SalesGameArchived, _source.Archives, _archives,
            x => AppStrings.SalesGameArchiveReview(PointText(x.PointId), x.Text));
        AddRows(AppStrings.SalesGameUpdated, _source.Updates, _updates,
            x => AppStrings.SalesGameUpdateReview(PointText(x.PointId), x.Text));
        var apply = new Button { Text = AppStrings.SalesGameApplySelected };
        apply.Clicked += async (_, _) =>
        {
            var selected = new SalesGameExtraction();
            selected.Adds.AddRange(_source.Adds.Where((_, i) => _adds[i].IsChecked));
            selected.Priorities.AddRange(_source.Priorities.Where((_, i) => _priorities[i].IsChecked));
            selected.Archives.AddRange(_source.Archives.Where((_, i) => _archives[i].IsChecked));
            selected.Updates.AddRange(_source.Updates.Where((_, i) => _updates[i].IsChecked));
            if (selected.Adds.Count + selected.Priorities.Count + selected.Archives.Count +
                selected.Updates.Count == 0)
            {
                await DisplayAlert(AppStrings.SalesGameReview, AppStrings.SalesGameNoSelectedChanges,
                    AppStrings.Ok);
                return;
            }
            await CompleteAsync(selected);
        };
        var cancel = new Button { Text = AppStrings.Cancel };
        cancel.Clicked += async (_, _) => await CompleteAsync(null);
        _body.Children.Add(apply); _body.Children.Add(cancel);
    }
    private void AddRows<T>(string title, IReadOnlyList<T> rows, List<CheckBox> checks, Func<T, string> describe)
    {
        if (rows.Count == 0) return;
        _body.Children.Add(ReviewHeading(title, 18));
        foreach (var row in rows)
        {
            var check = new CheckBox { IsChecked = true }; checks.Add(check);
            _body.Children.Add(ReviewChoice(check, describe(row)));
        }
    }
    private string PointText(int id) => _points.FirstOrDefault(point => point.Id == id)?.Text
        ?? AppStrings.SalesGamePointId(id);
    public static async Task<SalesGameExtraction?> ShowAsync(INavigation navigation,
        SalesGameExtraction source, IReadOnlyList<SalesGamePoint> points)
    {
        var page = new SalesGameExtractionReviewPage(source, points);
        await DiagnosticNavigation.PushModalAsync(navigation, page);
        DiagnosticLog.Write($"SalesGame extraction review displayed adds={source.Adds.Count} " +
            $"priorities={source.Priorities.Count} archives={source.Archives.Count} " +
            $"updates={source.Updates.Count} " + DiagnosticLog.StackState(navigation));
        return await page.Result;
    }
}

internal sealed class SalesGameRecommendationsReviewPage : SalesGameResultPage<bool>
{
    private readonly SalesGameRecommendations _recommendation;
    private readonly VerticalStackLayout _body = new() { Padding = 16, Spacing = 10 };
    private SalesGameRecommendationsReviewPage(SalesGameRecommendations recommendation)
    { _recommendation = recommendation; Content = new ScrollView { Content = _body }; ApplyLocalizedStrings(); }
    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SalesGameImportPreview; _body.Children.Clear();
        _body.Children.Add(ReviewHeading(Title));
        foreach (var item in _recommendation.LeadPriorities)
            _body.Children.Add(ReviewText(AppStrings.SalesGameLeadId(item.LeadId) + ": " +
                AppStrings.SalesGameLeadScore(item.Score, item.Reason)));
        foreach (var item in _recommendation.Focus)
            _body.Children.Add(ReviewText(AppStrings.SalesGameFocusHeading + ": " + item.Title + " · " + item.Reason));
        if (_recommendation.SetupCommands.Length > 0)
        {
            _body.Children.Add(ReviewText(AppStrings.SalesGameCommands + "\n" + _recommendation.SetupCommands));
            foreach (string change in _recommendation.SetupPreview?.Changes ?? [])
                _body.Children.Add(ReviewText(change));
            foreach (string deletion in _recommendation.SetupPreview?.Deletions ?? [])
                _body.Children.Add(ReviewText(deletion));
        }
        if (_recommendation.LeadPriorities.Count == 0 && _recommendation.Focus.Count == 0 &&
            _recommendation.SetupCommands.Length == 0)
            _body.Children.Add(ReviewText(AppStrings.SalesGameNoSuggestions));
        var accept = new Button { Text = AppStrings.SalesGameAccept };
        accept.Clicked += async (_, _) => await CompleteAsync(true);
        var cancel = new Button { Text = AppStrings.Cancel };
        cancel.Clicked += async (_, _) => await CompleteAsync(false);
        _body.Children.Add(accept); _body.Children.Add(cancel);
    }
    public static async Task<bool> ShowAsync(INavigation navigation, SalesGameRecommendations recommendation)
    { var page = new SalesGameRecommendationsReviewPage(recommendation); await DiagnosticNavigation.PushModalAsync(navigation, page); return await page.Result; }
}
