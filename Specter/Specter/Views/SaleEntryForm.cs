using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class SaleEntryForm : ContentView
{
    private readonly ClientDatabaseService _db;
    private readonly string _username;
    private readonly Page _host;
    private readonly bool _showConnection;
    private readonly Label _nameLabel = new() { Style = NameStyle() };
    private readonly Label _clientLabel = new() { Style = NameStyle() };
    private readonly Label _dateLabel = new() { Style = NameStyle() };
    private readonly Label _connectedLabel = new() { Style = NameStyle() };
    private readonly Label _connectedDateLabel = new() { Style = NameStyle() };
    private readonly Label _followUpLabel = new() { Style = NameStyle() };
    private readonly Label _followUpToggleLabel = new() { Style = NameStyle() };
    private readonly Entry _name = new() { Style = EntryStyle() };
    private readonly Entry _client = new() { Style = EntryStyle() };
    private readonly DatePicker _date = new() { Style = DateStyle(), Date = DateTime.Today };
    private readonly DatePicker _connectedDate = new() { Style = DateStyle(), Date = DateTime.Today };
    private readonly DatePicker _followUpDate = new() { Style = DateStyle(), Date = DateTime.Today };
    private readonly TimePicker _followUpTime = new()
    {
        Style = (Style)Application.Current!.Resources["SaleFollowUpTimePickerStyle"]
    };
    private readonly CheckBox _hasFollowUp = new()
    {
        Color = (Color)Application.Current!.Resources["PointBreakdownPositive"]
    };
    private readonly CheckBox _connected = new()
    {
        Color = (Color)Application.Current!.Resources["PointBreakdownPositive"]
    };
    private readonly Button _choices = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly HorizontalStackLayout _connectedRow;
    private readonly VerticalStackLayout _connectedDateRow;
    private readonly HorizontalStackLayout _followUpToggleRow;
    private readonly VerticalStackLayout _followUpRow;
    private readonly HashSet<int> _typeIds = [];
    private readonly HashSet<int> _conductIds = [];
    private bool _connectedDateEdited;
    private bool _settingConnectedDate;
    private bool _settingValues;
    private bool _requireTypes = true;
    private bool _limitToSelectedMonth = true;
    private readonly DateTime _defaultMinimumDate;
    private readonly DateTime _defaultMaximumDate;

    public event Action? DateEdited;
    public event Action? TextEdited;
    public event Action? SelectionsEdited;
    public event Action? ConnectedDateEdited;
    public event Action? ConnectedEdited;
    public event Action? FollowUpEdited;

    private static Style NameStyle() => (Style)Application.Current!.Resources["PointBreakdownNameStyle"];
    private static Style EntryStyle() => (Style)Application.Current!.Resources["DarkSearchEntryStyle"];
    private static Style DateStyle() => (Style)Application.Current!.Resources["StatsRangeDatePickerStyle"];

    public SaleEntryForm(ClientDatabaseService db, string username, Page host,
        bool showConnection, int? initialTypeId = null)
    {
        _db = db;
        _username = username;
        _host = host;
        _showConnection = showConnection;
        _defaultMinimumDate = _date.MinimumDate;
        _defaultMaximumDate = _date.MaximumDate;
        if (initialTypeId.HasValue) _typeIds.Add(initialTypeId.Value);
        _connectedRow = new HorizontalStackLayout { Spacing = 6,
            Children = { _connected, _connectedLabel }, IsVisible = showConnection };
        _connectedDateRow = new VerticalStackLayout { Spacing = 6,
            Children = { _connectedDateLabel, _connectedDate }, IsVisible = false };
        _followUpToggleRow = new HorizontalStackLayout { Spacing = 6,
            Children = { _hasFollowUp, _followUpToggleLabel } };
        _followUpRow = new VerticalStackLayout { Spacing = 6, IsVisible = false,
            Children = { _followUpLabel, _followUpDate, _followUpTime } };
        _hasFollowUp.CheckedChanged += (_, _) =>
        {
            _followUpRow.IsVisible = _hasFollowUp.IsChecked;
            if (!_settingValues) FollowUpEdited?.Invoke();
        };
        _followUpDate.DateSelected += (_, _) =>
        {
            if (!_settingValues) FollowUpEdited?.Invoke();
        };
        _followUpTime.PropertyChanged += (_, args) =>
        {
            if (!_settingValues && args.PropertyName == nameof(TimePicker.Time))
                FollowUpEdited?.Invoke();
        };
        _connected.CheckedChanged += (_, _) =>
        {
            _connectedDateRow.IsVisible = _showConnection && _connected.IsChecked;
            if (_settingValues) return;
            if (_connected.IsChecked)
            {
                _hasFollowUp.IsChecked = false;
                _followUpToggleRow.IsVisible = false;
                _connectedDateEdited = false;
                SetConnectedDate(_date.Date);
            }
            else _followUpToggleRow.IsVisible = true;
            ConnectedEdited?.Invoke();
        };
        _connectedDate.DateSelected += (_, _) =>
        {
            if (_settingValues || _settingConnectedDate) return;
            _connectedDateEdited = true;
            ConnectedDateEdited?.Invoke();
        };
        _date.DateSelected += (_, _) =>
        {
            if (_settingValues) return;
            if (_connected.IsChecked && !_connectedDateEdited) SetConnectedDate(_date.Date);
            DateEdited?.Invoke();
        };
        _name.TextChanged += (_, _) =>
        {
            if (!_settingValues) TextEdited?.Invoke();
        };
        _client.TextChanged += (_, _) =>
        {
            if (!_settingValues) TextEdited?.Invoke();
        };
        _choices.Clicked += async (_, _) => await ChooseAsync();
        Content = new VerticalStackLayout { Spacing = 8,
            Children = { _nameLabel, _name, _clientLabel, _client, _dateLabel, _date,
                _choices, _connectedRow, _connectedDateRow,
                _followUpToggleRow, _followUpRow } };
        ApplyLocalizedStrings();
    }

    public void SetRecord(SaleRecord record)
    {
        _name.Text = record.Sale.Name;
        _client.Text = record.Sale.ClientNumber;
        _date.Date = record.Sale.Date;
        _typeIds.Clear(); _typeIds.UnionWith(record.TypeIds);
        _conductIds.Clear(); _conductIds.UnionWith(record.ConductIds);
        _requireTypes = !record.Sale.ArchivedClientId.HasValue;
        _settingValues = true;
        _followUpToggleRow.IsVisible = record.Sale.StatusCode != SaleStatusValues.Connected;
        _hasFollowUp.IsChecked = record.Sale.FollowUpDate.HasValue;
        _followUpDate.Date = record.Sale.FollowUpDate?.Date ?? DateTime.Today;
        _followUpTime.Time = record.Sale.FollowUpDate?.TimeOfDay ?? TimeSpan.Zero;
        _settingValues = false;
        UpdateChoices();
    }

    public void SetMonth(DateTime month, DateTime defaultDate)
    {
        _limitToSelectedMonth = true;
        var start = new DateTime(month.Year, month.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        if (start < _date.MinimumDate)
        {
            _date.MinimumDate = start;
            _date.Date = defaultDate.Date;
            _date.MaximumDate = end;
        }
        else
        {
            _date.MaximumDate = end;
            _date.Date = defaultDate.Date;
            _date.MinimumDate = start;
        }
        _connectedDateEdited = false;
        if (_connected.IsChecked) SetConnectedDate(_date.Date);
    }

    public void SetImported(SaleImportRow row, DateTime fallbackDate)
    {
        _settingValues = true;
        _limitToSelectedMonth = false;
        _name.Text = row.Name;
        _client.Text = row.ClientNumber;
        DateTime date = row.Date ?? fallbackDate.Date;
        _date.MinimumDate = date < _defaultMinimumDate ? date : _defaultMinimumDate;
        _date.MaximumDate = date > _defaultMaximumDate ? date : _defaultMaximumDate;
        _date.Date = date;
        _typeIds.Clear(); _typeIds.UnionWith(row.TypeIds);
        _conductIds.Clear(); _conductIds.UnionWith(row.ConductIds);
        _connected.IsChecked = row.Connected;
        _connectedDateRow.IsVisible = row.Connected;
        SetConnectedDate(row.ConnectedDate ?? date);
        _connectedDateEdited = false;
        _hasFollowUp.IsChecked = !row.Connected && row.FollowUpDate.HasValue;
        _followUpToggleRow.IsVisible = !row.Connected;
        _followUpDate.Date = row.FollowUpDate?.Date ?? date;
        _followUpTime.Time = row.FollowUpDate?.TimeOfDay ?? TimeSpan.Zero;
        _settingValues = false;
        UpdateChoices();
    }

    public bool IsEmpty => string.IsNullOrWhiteSpace(_name.Text) &&
        string.IsNullOrWhiteSpace(_client.Text) && _typeIds.Count == 0 &&
        _conductIds.Count == 0 && !_connected.IsChecked && !_hasFollowUp.IsChecked;

    public SaleEntryDraft CreateDraft() => new(_username, _name.Text ?? "", _client.Text ?? "",
        _date.Date, _typeIds.ToArray(), _conductIds.ToArray(),
        _showConnection && _connected.IsChecked,
        _showConnection && _connected.IsChecked ? _connectedDate.Date : null,
        _limitToSelectedMonth,
        _hasFollowUp.IsChecked && !_connected.IsChecked && _followUpToggleRow.IsVisible
            ? _followUpDate.Date.Add(_followUpTime.Time) : null);

    public SaleEntryError Validate(DateTime? month = null) =>
        SaleEntryValidation.Check(CreateDraft(), month, _requireTypes);

    public void ApplyLocalizedStrings()
    {
        _nameLabel.Text = AppStrings.SaleName;
        _clientLabel.Text = AppStrings.SaleClientNumber;
        _dateLabel.Text = AppStrings.SaleDate;
        _connectedLabel.Text = AppStrings.Connected;
        _connectedDateLabel.Text = AppStrings.SaleConnectedDate;
        _followUpLabel.Text = AppStrings.SaleFollowUpDate;
        _followUpToggleLabel.Text = AppStrings.SaleHasFollowUpDate;
        UpdateChoices();
    }

    private void SetConnectedDate(DateTime date)
    {
        _settingConnectedDate = true;
        _connectedDate.Date = date;
        _settingConnectedDate = false;
    }

    private async Task ChooseAsync()
    {
        var selector = new ConductsPromptPage(_db, _username, _typeIds, _conductIds,
            requireTypes: _requireTypes);
        await DiagnosticNavigation.PushAsync(_host.Navigation, selector);
        var result = await selector.WaitForResultAsync();
        if (result == null) return;
        _typeIds.Clear(); _typeIds.UnionWith(result.TypeIds);
        _conductIds.Clear(); _conductIds.UnionWith(result.ConductIds);
        UpdateChoices();
        SelectionsEdited?.Invoke();
    }

    private void UpdateChoices() =>
        _choices.Text = AppStrings.SaleSelections(_typeIds.Count, _conductIds.Count);
}
