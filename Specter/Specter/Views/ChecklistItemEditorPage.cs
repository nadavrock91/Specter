using System.Globalization;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class ChecklistItemEditorPage : LocalizedContentPage
{
    private readonly Func<string, string, int?, Task<bool>> _save;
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
    private readonly bool _hasSeveralRules;
    private bool _saving;

    public ChecklistItemEditorPage(ShiftChecklistItem item,
        IReadOnlyList<RewardRule> rules,
        Func<string, string, int?, Task<bool>> save,
        Func<Task> openRules)
    {
        _save = save;
        _openRules = openRules;
        _hasSeveralRules = rules.Count > 1;
        Style = (Style)Application.Current!.Resources["ChecklistEditorPageStyle"];
        _text.Style = (Style)Application.Current.Resources["ChecklistEditorEntryStyle"];
        _points.Style = (Style)Application.Current.Resources["ChecklistEditorEntryStyle"];
        _type.Style = (Style)Application.Current.Resources["ChecklistEditorPickerStyle"];
        foreach (var label in new[] { _textLabel, _typeLabel, _pointsLabel })
            label.Style = (Style)Application.Current.Resources["PointBreakdownNameStyle"];
        _text.Text = item.Text;
        _points.Keyboard = Keyboard.Numeric;
        _points.Text = rules.Count == 1 && rules[0] is
            { IsEnabled: true, RuleType: RewardRuleTypes.PerUnit,
                TriggerCode: RewardTriggerCodes.Live } rule
                ? rule.PointsPerUnit.ToString(CultureInfo.InvariantCulture) : "";
        _severalRules.IsVisible = _hasSeveralRules;
        _points.IsVisible = !_hasSeveralRules;
        _pointsLabel.IsVisible = !_hasSeveralRules;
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
                    _pointsLabel, _points, _severalRules,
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
        _type.SelectedIndex = item.ItemType == ShiftChecklistItemTypes.Number ? 1 : 0;
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.EditChecklistItem;
        _textLabel.Text = AppStrings.ChecklistItemText;
        _typeLabel.Text = AppStrings.ChecklistChooseItemType;
        _pointsLabel.Text = AppStrings.ChecklistItemPoints;
        int selected = _type.SelectedIndex;
        _type.Items.Clear();
        _type.Items.Add(AppStrings.ChecklistTickItem);
        _type.Items.Add(AppStrings.ChecklistNumberItem);
        _type.SelectedIndex = selected < 0 ? 0 : selected;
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
            if (!_hasSeveralRules && !string.IsNullOrWhiteSpace(_points.Text))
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
            if (await _save(_text.Text ?? "", type, points))
                await DiagnosticNavigation.PopAsync(Navigation);
        }
        finally
        {
            _saving = false;
            _saveButton.IsEnabled = true;
        }
    }
}
