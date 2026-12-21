using Specter.Services;

namespace Specter.Views;

public sealed record SaleSelectionResult(IReadOnlyList<int> TypeIds, IReadOnlyList<int> ConductIds);

public sealed class ConductsPromptPage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly bool _showTypes;
    private readonly bool _requireTypes;
    private readonly HashSet<int> _typeIds;
    private readonly HashSet<int> _conductIds;
    private readonly Label _typesHeading = new() { TextColor = Colors.White };
    private readonly Label _conductsHeading = new() { TextColor = Colors.White };
    private readonly VerticalStackLayout _types = new() { Spacing = 4 };
    private readonly VerticalStackLayout _conducts = new() { Spacing = 4 };
    private readonly Button _newConduct = new() { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
    private readonly Button _ok = new() { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
    private readonly Button _cancel = new() { BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
    private readonly TaskCompletionSource<SaleSelectionResult?> _result = new();
    private bool _closing;

    public ConductsPromptPage(ClientDatabaseService db, string username,
        IEnumerable<int>? typeIds = null, IEnumerable<int>? conductIds = null,
        bool showTypes = true, bool requireTypes = true)
    {
        _sales = new SalesService(db);
        _username = username;
        _showTypes = showTypes;
        _requireTypes = requireTypes;
        _typeIds = typeIds?.ToHashSet() ?? [];
        _conductIds = conductIds?.ToHashSet() ?? [];
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _typesHeading.IsVisible = showTypes;
        _types.IsVisible = showTypes;
        _newConduct.Clicked += async (_, _) =>
        {
            string? name = await DisplayPromptAsync(AppStrings.NewConduct, AppStrings.ConductName,
                AppStrings.Ok, AppStrings.Cancel);
            if (string.IsNullOrWhiteSpace(name)) return;
            var item = await _sales.AddConductAsync(_username, name.Trim());
            _conductIds.Add(item.Id);
            await RenderAsync();
        };
        _ok.Clicked += async (_, _) =>
        {
            if (_showTypes && _requireTypes && _typeIds.Count == 0)
            {
                await DisplayAlert(AppStrings.SalesTitle, AppStrings.ChooseSaleType, AppStrings.Ok);
                return;
            }
            await CompleteAsync(new(_typeIds.ToList(), _conductIds.ToList()));
        };
        _cancel.Clicked += async (_, _) => await CompleteAsync(null);
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(20), Spacing = 12,
            Children = { _typesHeading, _types, _conductsHeading, _conducts, _newConduct,
                new HorizontalStackLayout { Spacing = 8, Children = { _ok, _cancel } } }
        } };
        NavigatedFrom += (_, _) => { if (!_closing) _result.TrySetResult(null); };
        ApplyLocalizedStrings();
        _ = RenderAsync();
    }

    public Task<SaleSelectionResult?> WaitForResultAsync() => _result.Task;

    private async Task RenderAsync()
    {
        _types.Children.Clear();
        _conducts.Children.Clear();
        if (_showTypes)
            foreach (var item in await _sales.GetTypesAsync(_username))
                AddChoice(_types, item.Id, item.Name, _typeIds);
        foreach (var item in await _sales.GetConductsAsync(_username))
            AddChoice(_conducts, item.Id, item.Name, _conductIds);
    }

    private static void AddChoice(VerticalStackLayout host, int id, string name, HashSet<int> selected)
    {
        var check = new CheckBox { IsChecked = selected.Contains(id) };
        check.CheckedChanged += (_, e) => { if (e.Value) selected.Add(id); else selected.Remove(id); };
        host.Children.Add(new HorizontalStackLayout { Spacing = 8, Children =
        {
            check, new Label { Text = name, TextColor = Colors.White, VerticalTextAlignment = TextAlignment.Center }
        } });
    }

    private async Task CompleteAsync(SaleSelectionResult? result)
    {
        if (_closing) return;
        _closing = true;
        await DiagnosticNavigation.PopAsync(Navigation);
        _result.TrySetResult(result);
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SaleConductsEdit;
        _typesHeading.Text = AppStrings.SaleTypesHeading;
        _conductsHeading.Text = AppStrings.ConductsHeading;
        _newConduct.Text = AppStrings.NewConduct;
        _ok.Text = AppStrings.Ok;
        _cancel.Text = AppStrings.Cancel;
    }
}
