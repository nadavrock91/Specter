using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class AddSalePage : LocalizedContentPage
{
    private readonly ClientDatabaseService _db;
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly int? _saleId;
    private SaleRecord? _record;
    private readonly Label _nameLabel = new() { TextColor = Colors.White };
    private readonly Label _clientLabel = new() { TextColor = Colors.White };
    private readonly Label _dateLabel = new() { TextColor = Colors.White };
    private readonly Entry _name = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Entry _client = new() { TextColor = Colors.White, BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly DatePicker _date = new() { Date = DateTime.Today, TextColor = Colors.White,
        BackgroundColor = Color.FromArgb("#2A2A3E") };
    private readonly Button _choices = new() { BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
    private readonly Button _save = new() { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
    private readonly Button _cancel = new() { BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
    private readonly HashSet<int> _typeIds = [];
    private readonly HashSet<int> _conductIds = [];
    private bool _loaded;
    private bool _saving;

    public AddSalePage(ClientDatabaseService db, string username, int? saleId = null,
        int? initialTypeId = null)
    {
        _db = db;
        _sales = new SalesService(db);
        _username = username;
        _saleId = saleId;
        if (!saleId.HasValue && initialTypeId.HasValue) _typeIds.Add(initialTypeId.Value);
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _choices.Clicked += async (_, _) => await ChooseAsync();
        _save.Clicked += async (_, _) => await SaveAsync();
        _cancel.Clicked += async (_, _) => await DiagnosticNavigation.PopAsync(Navigation);
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(20), Spacing = 12,
            Children = { _nameLabel, _name, _clientLabel, _client, _dateLabel, _date, _choices,
                new HorizontalStackLayout { Spacing = 8, Children = { _save, _cancel } } }
        } };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync() || _loaded) return;
        _loaded = true;
        if (_saleId.HasValue)
        {
            _record = await _sales.GetByIdAsync(_username, _saleId.Value);
            if (_record == null) return;
            _name.Text = _record.Sale.Name;
            _client.Text = _record.Sale.ClientNumber;
            _date.Date = _record.Sale.Date;
            _typeIds.UnionWith(_record.TypeIds);
            _conductIds.UnionWith(_record.ConductIds);
            UpdateChoices();
        }
    }

    private async Task ChooseAsync()
    {
        var selector = new ConductsPromptPage(_db, _username, _typeIds, _conductIds,
            requireTypes: _record?.Sale.ArchivedClientId == null);
        await DiagnosticNavigation.PushAsync(Navigation, selector);
        var result = await selector.WaitForResultAsync();
        if (result == null) return;
        _typeIds.Clear(); _typeIds.UnionWith(result.TypeIds);
        _conductIds.Clear(); _conductIds.UnionWith(result.ConductIds);
        UpdateChoices();
    }

    private async Task SaveAsync()
    {
        if (_saving) return;
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            await DisplayAlert(AppStrings.SalesTitle, AppStrings.SaleNameRequired, AppStrings.Ok);
            return;
        }
        if (string.IsNullOrWhiteSpace(_client.Text))
        {
            await DisplayAlert(AppStrings.SalesTitle, AppStrings.SaleClientRequired, AppStrings.Ok);
            return;
        }
        if (_typeIds.Count == 0 && _record?.Sale.ArchivedClientId == null)
        {
            await DisplayAlert(AppStrings.SalesTitle, AppStrings.ChooseSaleType, AppStrings.Ok);
            return;
        }
        _saving = true;
        try
        {
            var sale = _record?.Sale ?? new Sale { Username = _username };
            sale.Name = _name.Text.Trim();
            sale.ClientNumber = _client.Text.Trim();
            sale.Date = _date.Date;
            await _sales.SaveAsync(sale, _typeIds, _conductIds);
            await DiagnosticNavigation.PopAsync(Navigation);
        }
        finally { _saving = false; }
    }

    private void UpdateChoices() =>
        _choices.Text = AppStrings.SaleSelections(_typeIds.Count, _conductIds.Count);

    protected override void ApplyLocalizedStrings()
    {
        Title = _saleId.HasValue ? AppStrings.EditSale : AppStrings.AddSale;
        _nameLabel.Text = AppStrings.SaleName;
        _clientLabel.Text = AppStrings.SaleClientNumber;
        _dateLabel.Text = AppStrings.SaleDate;
        _save.Text = AppStrings.Save;
        _cancel.Text = AppStrings.Cancel;
        UpdateChoices();
    }
}
