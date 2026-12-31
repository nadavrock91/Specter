using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class AddSalePage : LocalizedContentPage
{
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly int? _saleId;
    private SaleRecord? _record;
    private readonly SaleEntryForm _form;
    private readonly Button _save = new() { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
    private readonly Button _cancel = new() { BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
    private bool _loaded;
    private bool _saving;

    public AddSalePage(ClientDatabaseService db, string username, int? saleId = null,
        int? initialTypeId = null)
    {
        _sales = new SalesService(db);
        _username = username;
        _saleId = saleId;
        _form = new SaleEntryForm(db, username, this, false,
            !saleId.HasValue ? initialTypeId : null);
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _save.Clicked += async (_, _) => await SaveAsync();
        _cancel.Clicked += async (_, _) => await DiagnosticNavigation.PopAsync(Navigation);
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(20), Spacing = 12,
            Children = { _form,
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
            _form.SetRecord(_record);
        }
    }

    private async Task SaveAsync()
    {
        if (_saving) return;
        var error = _form.Validate();
        if (error != SaleEntryError.None)
        {
            await DisplayAlert(AppStrings.SalesTitle, AppStrings.SaleEntryErrorMessage(error), AppStrings.Ok);
            return;
        }
        _saving = true;
        try
        {
            var sale = _record?.Sale ?? new Sale { Username = _username };
            var draft = _form.CreateDraft();
            sale.Name = draft.Name.Trim();
            sale.ClientNumber = draft.ClientNumber.Trim();
            sale.Date = draft.Date;
            sale.FollowUpDate = draft.FollowUpDate;
            await _sales.SaveAsync(sale, draft.TypeIds, draft.ConductIds);
            await DiagnosticNavigation.PopAsync(Navigation);
        }
        finally { _saving = false; }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _saleId.HasValue ? AppStrings.EditSale : AppStrings.AddSale;
        _form.ApplyLocalizedStrings();
        _save.Text = AppStrings.Save;
        _cancel.Text = AppStrings.Cancel;
    }
}
