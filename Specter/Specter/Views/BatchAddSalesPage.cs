using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public readonly record struct BatchSaleResult(DateTime Month, IReadOnlyList<int> SaleIds,
    bool FirstConnected);

public sealed class BatchAddSalesPage : LocalizedContentPage
{
    private sealed class Row(SaleEntryForm form, Frame card, Label heading,
        Label error, Button remove)
    {
        public SaleEntryForm Form { get; } = form;
        public Frame Card { get; } = card;
        public Label Heading { get; } = heading;
        public Label Error { get; } = error;
        public Button Remove { get; } = remove;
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
    private readonly List<Row> _rows = [];
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private bool _settingPicker;
    private bool _saving;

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
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(16), Spacing = 12,
            Children = { monthPanel, _rowCards, _addRow,
                new HorizontalStackLayout { Spacing = 8, Children = { _saveAll, _cancel } } }
        } };
        _monthPicker.SelectedIndexChanged += (_, _) =>
        {
            if (_settingPicker || _monthPicker.SelectedIndex < 0) return;
            _month = _monthPicker.SelectedIndex == 0
                ? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
                : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
            foreach (var row in _rows)
            {
                row.Form.SetMonth(_month, DefaultDate());
                row.Error.IsVisible = false;
            }
        };
        _addRow.Clicked += (_, _) => AddRow();
        _saveAll.Clicked += async (_, _) => await SaveAsync();
        _cancel.Clicked += async (_, _) => await _result.CompleteAsync(Navigation, null);
        AddRow();
        ApplyLocalizedStrings();
    }

    public Task<BatchSaleResult?> WaitForResultAsync() => _result.WaitAsync();

    private DateTime DefaultDate() => _month.Year == DateTime.Today.Year &&
        _month.Month == DateTime.Today.Month
        ? DateTime.Today : _month.AddMonths(1).AddDays(-1);

    private void AddRow()
    {
        var form = new SaleEntryForm(_db, _username, this, true);
        form.SetMonth(_month, DefaultDate());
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
        var card = new Frame
        {
            Style = (Style)Application.Current.Resources["PointBreakdownCardStyle"],
            Content = new VerticalStackLayout { Spacing = 8,
                Children = { heading, form, error, remove } }
        };
        var row = new Row(form, card, heading, error, remove);
        remove.Clicked += (_, _) =>
        {
            _rows.Remove(row);
            _rowCards.Children.Remove(card);
            UpdateRows();
        };
        _rows.Add(row);
        _rowCards.Children.Add(card);
        UpdateRows();
    }

    private void UpdateRows()
    {
        for (int index = 0; index < _rows.Count; index++)
        {
            _rows[index].Heading.Text = AppStrings.BatchSalesRow(index + 1);
            _rows[index].Remove.Text = AppStrings.BatchSalesRemoveRow;
        }
    }

    private bool ShowValidation(IReadOnlyList<SaleEntryError> errors)
    {
        bool valid = true;
        for (int index = 0; index < _rows.Count; index++)
        {
            var error = errors[index];
            _rows[index].Error.IsVisible = error != SaleEntryError.None;
            _rows[index].Error.Text = AppStrings.SaleEntryErrorMessage(error);
            valid &= error == SaleEntryError.None;
        }
        return valid;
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
        if (!ShowValidation(errors)) return;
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
            if (!ShowValidation(errors)) return;
            await _result.CompleteAsync(Navigation,
                new BatchSaleResult(_month, saved.SaleIds, entries[0].Connected));
        }
        finally
        {
            _saving = false;
            _saveAll.IsEnabled = true;
            _rowCards.IsEnabled = true;
            _monthPicker.IsEnabled = true;
            _addRow.IsEnabled = true;
            _cancel.IsEnabled = true;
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
        foreach (var row in _rows)
        {
            row.Form.ApplyLocalizedStrings();
            if (row.Error.IsVisible)
                row.Error.Text = AppStrings.SaleEntryErrorMessage(row.Form.Validate(_month));
        }
        UpdateRows();
    }
}
