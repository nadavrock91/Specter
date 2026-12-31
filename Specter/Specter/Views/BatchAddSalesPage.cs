using Specter.Models;
using Specter.Services;
using Microsoft.Maui.Layouts;

namespace Specter.Views;

public readonly record struct BatchSaleResult(DateTime Month, IReadOnlyList<int> SaleIds,
    bool FirstConnected);

public sealed class BatchAddSalesPage : LocalizedContentPage
{
    private sealed class Row(SaleEntryForm form, Frame card, Label heading,
        Label error, Button remove, Button acceptSaleDate, Button acceptConnectedDate)
    {
        public SaleEntryForm Form { get; } = form;
        public Frame Card { get; } = card;
        public Label Heading { get; } = heading;
        public Label Error { get; } = error;
        public Button Remove { get; } = remove;
        public Button AcceptSaleDate { get; } = acceptSaleDate;
        public Button AcceptConnectedDate { get; } = acceptConnectedDate;
        public List<SaleImportIssue> Issues { get; } = [];
        public bool WasValidated { get; set; }
    }

    private readonly ClientDatabaseService _db;
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly PageResultCompletion<BatchSaleResult> _result = new();
    private readonly Label _monthHeading = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"]
    };
    private readonly Picker _monthPicker = new()
    {
        Style = (Style)Application.Current!.Resources["StatsRangePickerStyle"]
    };
    private readonly VerticalStackLayout _rowCards = new() { Spacing = 10 };
    private readonly ScrollView _rowsScroll = new();
    private readonly Label _problemSummary = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
        FontAttributes = FontAttributes.Bold
    };
    private readonly Button _nextProblem = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"],
        IsVisible = false, Margin = new Thickness(0, 0, 8, 6)
    };
    private readonly Button _addRow = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Button _saveAll = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Button _cancel = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Button _copyPrompt = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Button _pasteSales = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly List<Row> _rows = [];
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private bool _settingPicker;
    private bool _saving;
    private bool _importing;
    private int _lastProblemIndex = -1;

    public BatchAddSalesPage(ClientDatabaseService db, string username)
    {
        _db = db;
        _sales = new SalesService(db);
        _username = username;
        Style = (Style)Application.Current!.Resources["SaleBatchPageStyle"];
        var monthPanel = new Frame
        {
            Style = (Style)Application.Current.Resources["PointBreakdownPanelStyle"],
            Content = new VerticalStackLayout { Spacing = 6,
                Children = { _monthHeading, _monthPicker } }
        };
        var actionBar = new Frame
        {
            Style = (Style)Application.Current.Resources["PointBreakdownPanelStyle"],
            Content = new VerticalStackLayout { Spacing = 6, Children =
            {
                _problemSummary,
                new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
                    Children = { _saveAll, _cancel, _nextProblem } }
            } }
        };
        _saveAll.Margin = new Thickness(0, 0, 8, 6);
        _cancel.Margin = new Thickness(0, 0, 8, 6);
        var fixedHeader = new VerticalStackLayout
        {
            Style = (Style)Application.Current.Resources["SaleBatchHeaderStyle"],
            Spacing = 8,
            Children = { monthPanel,
                new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
                    Children = { _copyPrompt, _pasteSales } },
                actionBar }
        };
        _rowsScroll.Style = (Style)Application.Current.Resources["SaleBatchRowsScrollStyle"];
        _rowsScroll.Content = new VerticalStackLayout
        {
            Padding = new Thickness(16), Spacing = 12,
            Children = { _rowCards, _addRow }
        };
        var body = new Grid { RowDefinitions =
        {
            new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)
        } };
        body.Add(fixedHeader, 0, 0);
        body.Add(_rowsScroll, 0, 1);
        Content = body;
        _monthPicker.SelectedIndexChanged += (_, _) =>
        {
            if (_settingPicker || _monthPicker.SelectedIndex < 0) return;
            _month = _monthPicker.SelectedIndex == 0
                ? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
                : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
            foreach (var row in _rows)
            {
                if (!row.Form.CreateDraft().LimitToSelectedMonth) continue;
                row.Form.SetMonth(_month, DefaultDate());
                row.WasValidated = false;
                RenderRowError(row);
            }
        };
        _addRow.Clicked += (_, _) => AddRow();
        _copyPrompt.Clicked += async (_, _) => await CopyPromptAsync();
        _pasteSales.Clicked += async (_, _) => await PasteSalesAsync();
        _nextProblem.Clicked += async (_, _) => await ScrollToProblemAsync(false);
        _saveAll.Clicked += async (_, _) => await SaveAsync();
        _cancel.Clicked += async (_, _) => await _result.CompleteAsync(Navigation, null);
        AddRow();
        ApplyLocalizedStrings();
    }

    public Task<BatchSaleResult?> WaitForResultAsync() => _result.WaitAsync();

    private DateTime DefaultDate() => _month.Year == DateTime.Today.Year &&
        _month.Month == DateTime.Today.Month
        ? DateTime.Today : _month.AddMonths(1).AddDays(-1);

    private void AddRow(SaleImportRow? imported = null)
    {
        var form = new SaleEntryForm(_db, _username, this, true);
        form.SetMonth(_month, DefaultDate());
        if (imported != null) form.SetImported(imported, DefaultDate());
        var heading = new Label
        {
            Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
            FontAttributes = FontAttributes.Bold
        };
        var error = new Label
        {
            Style = (Style)Application.Current.Resources["SaleEntryErrorStyle"],
            IsVisible = false
        };
        var remove = new Button
        {
            Style = (Style)Application.Current.Resources["SaleEntryButtonStyle"]
        };
        var acceptSaleDate = new Button
        {
            Style = (Style)Application.Current.Resources["SaleEntryButtonStyle"],
            IsVisible = false
        };
        var acceptConnectedDate = new Button
        {
            Style = (Style)Application.Current.Resources["SaleEntryButtonStyle"],
            IsVisible = false
        };
        var card = new Frame
        {
            Style = (Style)Application.Current.Resources["PointBreakdownCardStyle"],
            Content = new VerticalStackLayout { Spacing = 8,
                Children = { heading, form, error, acceptSaleDate, acceptConnectedDate, remove } }
        };
        var row = new Row(form, card, heading, error, remove,
            acceptSaleDate, acceptConnectedDate);
        if (imported != null) row.Issues.AddRange(imported.Issues);
        row.WasValidated = imported != null;
        form.TextEdited += () => RenderRowError(row);
        form.DateEdited += () =>
        {
            row.Issues.RemoveAll(issue => issue.Kind is SaleImportIssueKind.MissingDate or
                SaleImportIssueKind.InvalidDate);
            RenderRowError(row);
        };
        form.SelectionsEdited += () =>
        {
            row.Issues.RemoveAll(issue => issue.Kind is SaleImportIssueKind.UnknownSaleType or
                SaleImportIssueKind.UnknownConduct);
            RenderRowError(row);
        };
        form.ConnectedDateEdited += () =>
        {
            row.Issues.RemoveAll(issue => issue.Kind == SaleImportIssueKind.ConnectedDateDefaulted);
            RenderRowError(row);
        };
        form.ConnectedEdited += () =>
        {
            if (!form.CreateDraft().Connected)
                row.Issues.RemoveAll(issue => issue.Kind == SaleImportIssueKind.ConnectedDateDefaulted);
            RenderRowError(row);
        };
        form.FollowUpEdited += () =>
        {
            row.Issues.RemoveAll(issue => issue.Kind == SaleImportIssueKind.InvalidFollowUpDate);
            RenderRowError(row);
        };
        acceptSaleDate.Clicked += (_, _) =>
        {
            row.Issues.RemoveAll(issue => issue.Kind is SaleImportIssueKind.MissingDate or
                SaleImportIssueKind.InvalidDate);
            RenderRowError(row);
        };
        acceptConnectedDate.Clicked += (_, _) =>
        {
            row.Issues.RemoveAll(issue => issue.Kind == SaleImportIssueKind.ConnectedDateDefaulted);
            RenderRowError(row);
        };
        remove.Clicked += (_, _) =>
        {
            _rows.Remove(row);
            _rowCards.Children.Remove(card);
            UpdateRows();
            UpdateProblemSummary();
        };
        _rows.Add(row);
        _rowCards.Children.Add(card);
        UpdateRows();
        RenderRowError(row);
    }

    private void UpdateRows()
    {
        for (int index = 0; index < _rows.Count; index++)
        {
            _rows[index].Heading.Text = AppStrings.BatchSalesRow(index + 1);
            _rows[index].Remove.Text = AppStrings.BatchSalesRemoveRow;
            _rows[index].AcceptSaleDate.Text = AppStrings.SaleImportAcceptSaleDate;
            _rows[index].AcceptConnectedDate.Text = AppStrings.SaleImportAcceptConnectedDate;
        }
    }

    private static string IssueText(SaleImportIssue issue) => issue.Kind switch
    {
        SaleImportIssueKind.MissingDate => AppStrings.SaleImportMissingDate,
        SaleImportIssueKind.InvalidDate => AppStrings.SaleImportInvalidDate(issue.Value),
        SaleImportIssueKind.UnknownSaleType => AppStrings.SaleImportUnknownType(issue.Value),
        SaleImportIssueKind.UnknownConduct => AppStrings.SaleImportUnknownConduct(issue.Value),
        SaleImportIssueKind.InvalidFollowUpDate => AppStrings.SaleImportInvalidFollowUpDate(issue.Value),
        _ => AppStrings.SaleImportConnectedDateDefaulted
    };

    private void RenderRowError(Row row, SaleEntryError? validation = null)
    {
        var messages = new List<string>();
        if (row.WasValidated)
        {
            var error = validation ?? row.Form.Validate(_month);
            if (error != SaleEntryError.None)
                messages.Add(AppStrings.SaleEntryErrorMessage(error));
        }
        messages.AddRange(row.Issues.Select(IssueText));
        row.Error.Text = string.Join(Environment.NewLine, messages);
        row.Error.IsVisible = messages.Count > 0;
        row.AcceptSaleDate.IsVisible = row.Issues.Any(issue =>
            issue.Kind is SaleImportIssueKind.MissingDate or SaleImportIssueKind.InvalidDate);
        row.AcceptConnectedDate.IsVisible = row.Issues.Any(issue =>
            issue.Kind == SaleImportIssueKind.ConnectedDateDefaulted);
        UpdateProblemSummary();
    }

    private void UpdateProblemSummary()
    {
        int problems = _rows.Count(row => row.Error.IsVisible);
        _problemSummary.Text = AppStrings.BatchSalesProblemSummary(_rows.Count, problems);
        _nextProblem.IsVisible = problems > 0;
    }

    private async Task ScrollToProblemAsync(bool first)
    {
        var indices = Enumerable.Range(0, _rows.Count)
            .Where(index => _rows[index].Error.IsVisible).ToList();
        if (indices.Count == 0) return;
        int target = first ? indices[0]
            : indices.Where(index => index > _lastProblemIndex)
                .DefaultIfEmpty(indices[0]).First();
        _lastProblemIndex = target;
        await Task.Yield();
        await _rowsScroll.ScrollToAsync(_rows[target].Card, ScrollToPosition.Start, true);
    }

    private bool ShowValidation(IReadOnlyList<SaleEntryError> errors)
    {
        bool valid = true;
        for (int index = 0; index < _rows.Count; index++)
        {
            var error = errors[index];
            _rows[index].WasValidated = true;
            RenderRowError(_rows[index], error);
            valid &= error == SaleEntryError.None && _rows[index].Issues.Count == 0;
        }
        return valid;
    }

    private async Task CopyPromptAsync()
    {
        var types = await _sales.GetTypesAsync(_username);
        var conducts = await _sales.GetConductsAsync(_username);
        var text = new SaleImportPromptText(AppStrings.SaleImportPromptInstruction,
            AppStrings.SaleImportPromptFormat, AppStrings.SaleImportAllowedTypes,
            AppStrings.SaleImportAllowedConducts, AppStrings.SaleImportExample,
            AppStrings.SaleImportExampleName, AppStrings.SaleImportExampleNumber,
            AppStrings.SaleImportNotesMarker);
        string prompt = SaleLlmExchange.BuildPrompt(types, conducts, DateTime.Today, text);
        string? copied = await SalesGameTextPage.ShowAsync(Navigation,
            () => AppStrings.SaleImportPromptPreview, prompt, true,
            () => AppStrings.SaleImportCopyPrompt);
        if (copied == null) return;
        await Clipboard.Default.SetTextAsync(copied);
        await DisplayAlert(AppStrings.AddSeveralSales, AppStrings.SalesGameCopied, AppStrings.Ok);
    }

    private async Task PasteSalesAsync()
    {
        if (_importing || _saving) return;
        _importing = true;
        _pasteSales.IsEnabled = false;
        try
        {
            string? json;
            try { json = await Clipboard.Default.GetTextAsync(); }
            catch { json = null; }
            if (string.IsNullOrWhiteSpace(json))
                json = await SalesGameTextPage.ShowAsync(Navigation,
                    () => AppStrings.SaleImportPasteBox, "", false,
                    () => AppStrings.SaleImportPasteSales);
            if (json == null) return;
            var types = await _sales.GetTypesAsync(_username);
            var conducts = await _sales.GetConductsAsync(_username);
            if (!SaleLlmExchange.TryParse(json, types, conducts, out var imported))
            {
                await DisplayAlert(AppStrings.AddSeveralSales, AppStrings.SaleImportInvalidJson,
                    AppStrings.Ok);
                return;
            }
            if (imported.Count == 0)
            {
                await DisplayAlert(AppStrings.AddSeveralSales, AppStrings.SaleImportNoRows,
                    AppStrings.Ok);
                return;
            }
            foreach (var row in _rows.Where(row => row.Form.IsEmpty).ToList())
            {
                _rows.Remove(row);
                _rowCards.Children.Remove(row.Card);
            }
            foreach (var item in imported) AddRow(item);
            UpdateRows();
            _lastProblemIndex = -1;
            await _rowsScroll.ScrollToAsync(0, 0, false);
        }
        finally
        {
            _importing = false;
            _pasteSales.IsEnabled = true;
        }
    }

    private async Task SaveAsync()
    {
        if (_saving) return;
        if (_rows.Count == 0)
        {
            await DisplayAlert(AppStrings.AddSeveralSales, AppStrings.BatchSalesEmpty, AppStrings.Ok);
            return;
        }
        var entries = _rows.Select(row => row.Form.CreateDraft()).ToArray();
        var errors = entries.Select(entry => SaleEntryValidation.Check(entry, _month)).ToArray();
        if (!ShowValidation(errors))
        {
            await ScrollToProblemAsync(true);
            return;
        }
        var names = (await _sales.GetTypesAsync(_username)).ToDictionary(type => type.Id, type => type.Name);
        var lines = entries.Select(entry => AppStrings.BatchSalesConfirmationRow(entry.Date,
            string.IsNullOrWhiteSpace(entry.Name) ? entry.ClientNumber : entry.Name,
            AppStrings.BatchSalesTypeNames(entry.TypeIds.Where(names.ContainsKey)
                .Select(id => names[id])),
            entry.Connected));
        bool confirmed = await DisplayAlert(AppStrings.BatchSalesConfirmationTitle(entries.Length),
            string.Join(Environment.NewLine, lines), AppStrings.BatchSalesSaveAll, AppStrings.Cancel);
        if (!confirmed) return;
        _saving = true;
        _saveAll.IsEnabled = false;
        _rowCards.IsEnabled = false;
        _monthPicker.IsEnabled = false;
        _addRow.IsEnabled = false;
        _cancel.IsEnabled = false;
        _copyPrompt.IsEnabled = false;
        _pasteSales.IsEnabled = false;
        try
        {
            BatchSaleSaveResult saved;
            try
            {
                saved = await _sales.SaveBatchAsync(entries, _month);
            }
            catch
            {
                await DisplayAlert(AppStrings.AddSeveralSales, AppStrings.BatchSalesSaveFailed,
                    AppStrings.Ok);
                return;
            }
            errors = saved.Errors.ToArray();
            if (!ShowValidation(errors))
            {
                await ScrollToProblemAsync(true);
                return;
            }
            DateTime latest = entries.Max(entry => entry.Date);
            await _result.CompleteAsync(Navigation,
                new BatchSaleResult(new DateTime(latest.Year, latest.Month, 1),
                    saved.SaleIds, entries[0].Connected));
        }
        finally
        {
            _saving = false;
            _saveAll.IsEnabled = true;
            _rowCards.IsEnabled = true;
            _monthPicker.IsEnabled = true;
            _addRow.IsEnabled = true;
            _cancel.IsEnabled = true;
            _copyPrompt.IsEnabled = true;
            _pasteSales.IsEnabled = true;
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.AddSeveralSales;
        FlowDirection = AppLayout.CurrentFlowDirection;
        _monthHeading.Text = AppStrings.BatchSalesMonth;
        _settingPicker = true;
        _monthPicker.Items.Clear();
        _monthPicker.Items.Add(AppStrings.BatchSalesThisMonth);
        _monthPicker.Items.Add(AppStrings.BatchSalesLastMonth);
        _monthPicker.SelectedIndex = _month.Year == DateTime.Today.Year &&
            _month.Month == DateTime.Today.Month ? 0 : 1;
        _settingPicker = false;
        _addRow.Text = AppStrings.BatchSalesAddRow;
        _saveAll.Text = AppStrings.BatchSalesSaveAll;
        _cancel.Text = AppStrings.Cancel;
        _copyPrompt.Text = AppStrings.SaleImportCopyPrompt;
        _pasteSales.Text = AppStrings.SaleImportPasteSales;
        _nextProblem.Text = AppStrings.BatchSalesNextProblem;
        foreach (var row in _rows)
        {
            row.Form.ApplyLocalizedStrings();
            if (row.Error.IsVisible) RenderRowError(row);
        }
        UpdateRows();
        UpdateProblemSummary();
    }
}
