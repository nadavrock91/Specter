using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class SalesPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _db;
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly Label _heading = new() { TextColor = Colors.White, FontSize = 20 };
    private readonly Label _clientLabel = new() { TextColor = Colors.White };
    private readonly Entry _client = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Label _dateLabel = new() { TextColor = Colors.White };
    private readonly DatePicker _date = new() { Date = DateTime.Today, TextColor = Colors.White,
        BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Button _choices = Button("#424242");
    private readonly Button _save = Button("#1565C0");
    private readonly Button _delete = Button("#6D4C41");
    private readonly Button _new = Button("#1565C0");
    private readonly Button _previous = Button("#424242");
    private readonly Button _next = Button("#424242");
    private readonly Button _today = Button("#424242");
    private readonly Label _monthLabel = new() { TextColor = Colors.White, FontSize = 18 };
    private readonly Label _summary = new() { TextColor = Colors.White };
    private readonly VerticalStackLayout _list = new() { Spacing = 8 };
    private readonly HashSet<int> _typeIds = [];
    private readonly HashSet<int> _conductIds = [];
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private SaleRecord? _editing;
    private bool _busy;
    private bool _loaded;

    public SalesPage(ClientDatabaseService db, string username)
    {
        _db = db;
        _sales = new SalesService(db);
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _choices.Clicked += async (_, _) => await ChooseAsync();
        _save.Clicked += async (_, _) => await SaveAsync();
        _delete.Clicked += async (_, _) => await DeleteAsync();
        _new.Clicked += (_, _) => ResetForm();
        _previous.Clicked += async (_, _) => { _month = _month.AddMonths(-1); await ReloadAsync(); };
        _next.Clicked += async (_, _) => { _month = _month.AddMonths(1); await ReloadAsync(); };
        _today.Clicked += async (_, _) =>
        {
            _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
            await ReloadAsync();
        };
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(16), Spacing = 10,
            Children = { _heading, _clientLabel, _client, _dateLabel, _date, _choices,
                new HorizontalStackLayout { Spacing = 8, Children = { _save, _delete, _new } },
                new HorizontalStackLayout { Spacing = 8, Children = { _previous, _monthLabel, _next, _today } },
                _summary, _list }
        } };
        ResetForm();
        ApplyLocalizedStrings();
    }

    private static Button Button(string color) => new()
    {
        BackgroundColor = Color.FromArgb(color), TextColor = Colors.White
    };

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        var notice = await _sales.TakeMigrationNoticeAsync();
        if (notice != null)
            await DisplayAlert(AppStrings.SalesTitle,
                AppStrings.SaleMigrationResult(notice.ConductCount, notice.LinkedArchiveCount), AppStrings.Ok);
        await ReloadAsync();
        _loaded = true;
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await ReloadAsync();
    }

    private async Task ChooseAsync()
    {
        var page = new ConductsPromptPage(_db, _username, _typeIds, _conductIds,
            requireTypes: _editing?.Sale.ArchivedClientId == null);
        await DiagnosticNavigation.PushAsync(Navigation, page);
        var result = await page.WaitForResultAsync();
        if (result == null) return;
        _typeIds.Clear(); _typeIds.UnionWith(result.TypeIds);
        _conductIds.Clear(); _conductIds.UnionWith(result.ConductIds);
        UpdateChoiceText();
    }

    private async Task SaveAsync()
    {
        if (_busy) return;
        if (string.IsNullOrWhiteSpace(_client.Text))
        {
            await DisplayAlert(AppStrings.SalesTitle, AppStrings.SaleClientRequired, AppStrings.Ok);
            return;
        }
        if (_typeIds.Count == 0 && _editing?.Sale.ArchivedClientId == null)
        {
            await DisplayAlert(AppStrings.SalesTitle, AppStrings.ChooseSaleType, AppStrings.Ok);
            return;
        }
        _busy = true;
        try
        {
            var sale = _editing?.Sale ?? new Sale { Username = _username };
            sale.ClientNumber = _client.Text.Trim();
            sale.Date = _date.Date;
            await _sales.SaveAsync(sale, _typeIds, _conductIds);
            _month = new(sale.Date.Year, sale.Date.Month, 1);
            ResetForm();
            await ReloadAsync();
        }
        finally { _busy = false; }
    }

    private async Task DeleteAsync()
    {
        if (_editing == null || _busy) return;
        if (!await DisplayAlert(AppStrings.Delete, AppStrings.DeleteSaleConfirm,
            AppStrings.Delete, AppStrings.Cancel)) return;
        _busy = true;
        try
        {
            await _sales.DeleteAsync(_editing.Sale);
            ResetForm();
            await ReloadAsync();
        }
        finally { _busy = false; }
    }

    private void ResetForm()
    {
        _editing = null;
        _client.Text = "";
        _date.Date = DateTime.Today;
        _typeIds.Clear(); _conductIds.Clear();
        _delete.IsVisible = false;
        _heading.Text = AppStrings.AddSale;
        UpdateChoiceText();
    }

    private void Edit(SaleRecord record)
    {
        _editing = record;
        _client.Text = record.Sale.ClientNumber;
        _date.Date = record.Sale.Date;
        _typeIds.Clear(); _typeIds.UnionWith(record.TypeIds);
        _conductIds.Clear(); _conductIds.UnionWith(record.ConductIds);
        _delete.IsVisible = true;
        _heading.Text = AppStrings.EditSale;
        UpdateChoiceText();
    }

    private void UpdateChoiceText() =>
        _choices.Text = AppStrings.SaleSelections(_typeIds.Count, _conductIds.Count);

    private async Task ReloadAsync()
    {
        var records = await _sales.GetMonthAsync(_username, _month);
        var types = (await _sales.GetTypesAsync(_username)).ToDictionary(x => x.Id);
        var conducts = (await _sales.GetConductsAsync(_username)).ToDictionary(x => x.Id);
        _monthLabel.Text = _month.ToString("MM/yyyy");
        var typeCounts = records.SelectMany(x => x.TypeIds).GroupBy(x => x)
            .Where(x => types.ContainsKey(x.Key)).Select(x => $"{types[x.Key].Name}: {x.Count()}");
        var conductCounts = records.SelectMany(x => x.ConductIds).GroupBy(x => x)
            .Where(x => conducts.ContainsKey(x.Key)).Select(x => $"{conducts[x.Key].Name}: {x.Count()}");
        _summary.Text = AppStrings.SalesCount(records.Count) + Environment.NewLine +
            AppStrings.SaleTypesHeading + ": " + string.Join(", ", typeCounts) + Environment.NewLine +
            AppStrings.ConductsHeading + ": " + string.Join(", ", conductCounts);
        _list.Children.Clear();
        foreach (var record in records)
        {
            var card = new Frame { BackgroundColor = Color.FromArgb("#2A2A3E"), Padding = new Thickness(10) };
            card.Content = new Label { TextColor = Colors.White,
                Text = record.Sale.Date.ToString("d") + "  " + record.Sale.ClientNumber + Environment.NewLine +
                    string.Join(", ", record.TypeIds.Where(types.ContainsKey).Select(id => types[id].Name)) +
                    Environment.NewLine +
                    string.Join(", ", record.ConductIds.Where(conducts.ContainsKey).Select(id => conducts[id].Name)) };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                string? action = await DisplayActionSheet(AppStrings.SalesTitle, AppStrings.Cancel,
                    null, AppStrings.Edit, AppStrings.Delete);
                if (action == AppStrings.Edit)
                {
                    Edit(record);
                    await ((ScrollView)Content).ScrollToAsync(0, 0, true);
                }
                else if (action == AppStrings.Delete)
                {
                    Edit(record);
                    await DeleteAsync();
                }
            };
            card.GestureRecognizers.Add(tap);
            _list.Children.Add(card);
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SalesTitle;
        _clientLabel.Text = AppStrings.SaleClientNumber;
        _dateLabel.Text = AppStrings.SaleDate;
        _save.Text = AppStrings.Save;
        _delete.Text = AppStrings.Delete;
        _new.Text = AppStrings.AddSale;
        _previous.Text = AppStrings.PreviousMonth;
        _next.Text = AppStrings.NextMonth;
        _today.Text = AppStrings.CurrentMonth;
        _heading.Text = _editing == null ? AppStrings.AddSale : AppStrings.EditSale;
        UpdateChoiceText();
        if (_loaded) _ = ReloadAsync();
    }
}
