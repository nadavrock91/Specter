using System.Globalization;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class ChecklistItemEditorPage : LocalizedContentPage
{
    private readonly Func<string, string, int?, bool, Task<bool>> _save;
    private readonly Func<Task> _openRules;
    private readonly Label _textLabel = new();
    private readonly Label _typeLabel = new();
    private readonly Label _pointsLabel = new();
    private readonly Entry _text = new();
    private readonly Entry _points = new();
    private readonly Picker _type = new();
    private readonly Button _severalRules = new();
    private readonly Button _saveButton = new();
    private readonly Button _cancelButton = new();
    private readonly CheckBox _doNotAskAgain = new();
    private readonly Label _doNotAskAgainLabel = new();
    private readonly bool _hasSeveralRules;
    private readonly bool _isNew;
    private readonly bool _showPointsField;
    private bool _saving;

    public ChecklistItemEditorPage(ShiftChecklistItem item,
        IReadOnlyList<RewardRule> rules,
        Func<string, string, int?, bool, Task<bool>> save,
        Func<Task> openRules, bool isNew = false, bool askPointsOnCreate = true)
    {
        _save = save;
        _openRules = openRules;
        _isNew = isNew;
        _hasSeveralRules = rules.Count > 1;
        _showPointsField = ShowsPointsField(isNew, askPointsOnCreate, rules.Count);
        Style = (Style)Application.Current!.Resources["ChecklistEditorPageStyle"];
        _text.Style = (Style)Application.Current.Resources["ChecklistEditorEntryStyle"];
        _points.Style = (Style)Application.Current.Resources["ChecklistEditorEntryStyle"];
        _type.Style = (Style)Application.Current.Resources["ChecklistEditorPickerStyle"];
        foreach (var label in new[] { _textLabel, _typeLabel, _pointsLabel })
            label.Style = (Style)Application.Current.Resources["PointBreakdownNameStyle"];
        _doNotAskAgainLabel.Style = (Style)Application.Current.Resources["PointBreakdownNameStyle"];
        _text.Text = item.Text;
        _points.Keyboard = Keyboard.Numeric;
        _points.Text = rules.Count == 1 && rules[0] is
            { IsEnabled: true, RuleType: RewardRuleTypes.PerUnit,
                TriggerCode: RewardTriggerCodes.Live } rule
                ? rule.PointsPerUnit.ToString(CultureInfo.InvariantCulture) : "";
        _severalRules.IsVisible = _hasSeveralRules;
        _points.IsVisible = _showPointsField;
        _pointsLabel.IsVisible = _showPointsField;
        var optOutRow = new Grid
        {
            ColumnSpacing = 8,
            IsVisible = isNew && askPointsOnCreate,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            }
        };
        optOutRow.Add(_doNotAskAgain, 0, 0);
        optOutRow.Add(_doNotAskAgainLabel, 1, 0);
        _severalRules.Clicked += async (_, _) => await _openRules();
        _saveButton.Clicked += async (_, _) => await SaveAsync();
        _cancelButton.Clicked += async (_, _) => await DiagnosticNavigation.PopAsync(Navigation);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16), Spacing = 12,
                Children =
                {
                    _textLabel, _text, _typeLabel, _type,
                    _pointsLabel, _points, optOutRow, _severalRules,
                    new FlexLayout
                    {
                        Direction = Microsoft.Maui.Layouts.FlexDirection.Row,
                        Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                        Children = { _saveButton, _cancelButton }
                    }
                }
            }
        };
        ApplyLocalizedStrings();
        _type.SelectedIndex = InitialTypeIndex(isNew, item.ItemType);
    }

    public static bool ShowsPointsField(bool isNew, bool askPointsOnCreate,
        int linkedRuleCount) => linkedRuleCount <= 1 && (!isNew || askPointsOnCreate);
    public static int InitialTypeIndex(bool isNew, string itemType) => isNew ? -1 :
        itemType == ShiftChecklistItemTypes.Number ? 1 : 0;

    protected override void ApplyLocalizedStrings()
    {
        Title = _isNew ? AppStrings.AddChecklistItemTitle : AppStrings.EditChecklistItem;
        _textLabel.Text = AppStrings.ChecklistItemText;
        _typeLabel.Text = AppStrings.ChecklistChooseItemType;
        _type.Title = AppStrings.ChecklistChooseItemType;
        _pointsLabel.Text = AppStrings.ChecklistItemPoints;
        _doNotAskAgainLabel.Text = AppStrings.ChecklistItemDoNotAskPoints;
        int selected = _type.SelectedIndex;
        _type.Items.Clear();
        _type.Items.Add(AppStrings.ChecklistTickItem);
        _type.Items.Add(AppStrings.ChecklistNumberItem);
        _type.SelectedIndex = selected < 0 && !_isNew ? 0 : selected;
        _severalRules.Text = AppStrings.ChecklistItemSeveralRulesAction;
        _saveButton.Text = AppStrings.Save;
        _cancelButton.Text = AppStrings.Cancel;
    }

    private async Task SaveAsync()
    {
        if (_saving) return;
        _saving = true;
        _saveButton.IsEnabled = false;
        try
        {
            int? points = null;
            if (_showPointsField && !string.IsNullOrWhiteSpace(_points.Text))
            {
                if (!int.TryParse(_points.Text, NumberStyles.Integer,
                    CultureInfo.CurrentCulture, out int parsed) &&
                    !int.TryParse(_points.Text, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out parsed))
                {
                    await DisplayAlert(AppStrings.Error,
                        AppStrings.ChecklistItemPointsInvalid, AppStrings.Ok);
                    return;
                }
                points = parsed;
            }
            string type = _type.SelectedIndex == 1
                ? ShiftChecklistItemTypes.Number : ShiftChecklistItemTypes.Tick;
            if (_type.SelectedIndex < 0)
            {
                await DisplayAlert(AppStrings.Error,
                    AppStrings.ChecklistChooseItemType, AppStrings.Ok);
                return;
            }
            if (await _save(_text.Text ?? "", type, points,
                _isNew && _doNotAskAgain.IsChecked))
                await DiagnosticNavigation.PopAsync(Navigation);
        }
        finally
        {
            _saving = false;
            _saveButton.IsEnabled = true;
        }
    }
}
