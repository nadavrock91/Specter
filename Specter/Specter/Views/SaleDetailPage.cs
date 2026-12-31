using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class SaleDetailPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _db;
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly int _saleId;
    private SaleRecord? _record;
    private Dictionary<int, string> _typeNames = new();
    private Dictionary<int, SaleType> _typeMap = new();
    private Dictionary<int, string> _conductNames = new();
    private readonly Label _name = new() { TextColor = Colors.White, FontSize = 22, FontAttributes = FontAttributes.Bold };
    private readonly Label _date = new() { TextColor = Colors.White };
    private readonly Label _client = new() { TextColor = Colors.White };
    private readonly SaleEstimatedAmountView _estimatedAmount = new();
    private readonly Label _types = new() { TextColor = Colors.White };
    private readonly Label _conducts = new() { TextColor = Colors.White };
    private readonly Label _status = new() { TextColor = Colors.White, FontAttributes = FontAttributes.Bold };
    private readonly Label _connectedDate = new() { TextColor = Colors.White };
    private readonly Label _followUpSummary = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"]
    };
    private readonly DatePicker _followUpDate = new()
    {
        Style = (Style)Application.Current!.Resources["StatsRangeDatePickerStyle"]
    };
    private readonly TimePicker _followUpTime = new()
    {
        Style = (Style)Application.Current!.Resources["SaleFollowUpTimePickerStyle"]
    };
    private readonly Button _setFollowUp = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Button _clearFollowUp = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Label _chooseDate = new() { TextColor = Colors.White };
    private readonly DatePicker _connectionDate = new() { Date = DateTime.Today, TextColor = Colors.White,
        BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Button _mark = new() { BackgroundColor = Color.FromArgb("#2E7D32"), TextColor = Colors.White };
    private readonly Button _unmark = new() { BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
    private readonly Button _edit = new() { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
    private readonly Button _delete = new() { BackgroundColor = Color.FromArgb("#6D4C41"), TextColor = Colors.White };
    private bool _busy;

    public SaleDetailPage(ClientDatabaseService db, string username, int saleId)
    {
        _db = db;
        _sales = new SalesService(db);
        _username = username;
        _saleId = saleId;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _mark.Clicked += async (_, _) =>
        {
            if (_busy) return;
            _busy = true;
            try { await _sales.SetConnectedAsync(_username, _saleId, _connectionDate.Date); await ReloadAsync(); }
            finally { _busy = false; }
        };
        _unmark.Clicked += async (_, _) =>
        {
            if (_busy) return;
            _busy = true;
            try { await _sales.SetNotConnectedAsync(_username, _saleId); await ReloadAsync(); }
            finally { _busy = false; }
        };
        _edit.Clicked += async (_, _) =>
            await DiagnosticNavigation.PushAsync(Navigation, new AddSalePage(_db, _username, _saleId));
        _setFollowUp.Clicked += async (_, _) =>
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await _sales.SetFollowUpDateAsync(_username, _saleId,
                    _followUpDate.Date.Add(_followUpTime.Time));
                await ReloadAsync();
            }
            finally { _busy = false; }
        };
        _clearFollowUp.Clicked += async (_, _) =>
        {
            if (_busy) return;
            _busy = true;
            try { await _sales.SetFollowUpDateAsync(_username, _saleId, null); await ReloadAsync(); }
            finally { _busy = false; }
        };
        _delete.Clicked += async (_, _) =>
        {
            if (_busy || _record == null) return;
            if (!await DisplayAlert(AppStrings.Delete, AppStrings.DeleteSaleConfirm,
                AppStrings.Delete, AppStrings.Cancel)) return;
            _busy = true;
            try
            {
                await _sales.DeleteAsync(_record.Sale);
                await DiagnosticNavigation.PopAsync(Navigation);
            }
            finally { _busy = false; }
        };
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(20), Spacing = 12,
            Children = { _name, _date, _client, _estimatedAmount, _types, _conducts, _status, _connectedDate,
                new Frame { Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
                    Content = new VerticalStackLayout { Spacing = 6, Children =
                    { _followUpSummary, _followUpDate, _followUpTime,
                        new FlexLayout { Direction = Microsoft.Maui.Layouts.FlexDirection.Row,
                            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                            Children = { _setFollowUp, _clearFollowUp } } } } },
                _chooseDate, _connectionDate, _mark, _unmark,
                new HorizontalStackLayout { Spacing = 8, Children = { _edit, _delete } } }
        } };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await ReloadAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _record = await _sales.GetByIdAsync(_username, _saleId);
        if (_record == null) return;
        _typeMap = (await _sales.GetTypesAsync(_username)).ToDictionary(x => x.Id);
        _typeNames = _typeMap.ToDictionary(x => x.Key, x => x.Value.Name);
        _conductNames = (await _sales.GetConductsAsync(_username)).ToDictionary(x => x.Id, x => x.Name);
        _connectionDate.Date = _record.Sale.ConnectedDate?.Date ?? DateTime.Today;
        _followUpDate.Date = _record.Sale.FollowUpDate?.Date ?? DateTime.Today;
        _followUpTime.Time = _record.Sale.FollowUpDate?.TimeOfDay ?? TimeSpan.Zero;
        Render();
    }

    private void Render()
    {
        if (_record == null) return;
        var sale = _record.Sale;
        _name.Text = string.IsNullOrWhiteSpace(sale.Name) ? sale.ClientNumber : sale.Name;
        _date.Text = AppStrings.SaleDate + ": " + sale.Date.ToString("d");
        _client.Text = AppStrings.SaleClientNumber + ": " + sale.ClientNumber;
        _estimatedAmount.SetData(SaleEstimatedAmounts.Summarize(_record, _typeMap));
        _types.Text = AppStrings.SaleTypesHeading + ": " +
            string.Join(", ", _record.TypeIds.Where(_typeNames.ContainsKey).Select(id => _typeNames[id]));
        _conducts.Text = AppStrings.ConductsHeading + ": " +
            string.Join(", ", _record.ConductIds.Where(_conductNames.ContainsKey).Select(id => _conductNames[id]));
        bool connected = sale.StatusCode == SaleStatusValues.Connected;
        _status.Text = AppStrings.SaleStatus + ": " +
            (connected ? AppStrings.Connected : AppStrings.NotConnected);
        _connectedDate.Text = connected && sale.ConnectedDate.HasValue
            ? AppStrings.ConnectedDate + ": " + sale.ConnectedDate.Value.ToString("d") : "";
        _unmark.IsEnabled = connected;
        _followUpSummary.Text = AppStrings.SaleFollowUpDate + ": " +
            (sale.FollowUpDate.HasValue ? sale.FollowUpDate.Value.ToString("g") :
                AppStrings.SaleNoFollowUpDate);
        _followUpDate.IsEnabled = !connected;
        _followUpTime.IsEnabled = !connected;
        _setFollowUp.IsEnabled = !connected;
        _clearFollowUp.IsEnabled = !connected && sale.FollowUpDate.HasValue;
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SaleDetail;
        _chooseDate.Text = AppStrings.ConnectedDate;
        _mark.Text = AppStrings.MarkConnected;
        _unmark.Text = AppStrings.MarkNotConnected;
        _edit.Text = AppStrings.Edit;
        _delete.Text = AppStrings.Delete;
        _setFollowUp.Text = AppStrings.SaleChangeFollowUpDate;
        _clearFollowUp.Text = AppStrings.SaleClearFollowUpDate;
        Render();
    }
}
