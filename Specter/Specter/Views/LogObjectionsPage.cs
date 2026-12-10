using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class LogObjectionsPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Label _leadTypeLabel = CreateHeading();
    private readonly Label _linkLeadLabel = CreateHeading();
    private readonly Label _objectionLabel = CreateHeading();
    private readonly Label _outcomeLabel = CreateHeading();
    private readonly Label _wordsLabel = CreateHeading();
    private readonly Label _pendingLabel = CreateHeading();
    private readonly Label _linkedLeadLabel = CreateSecondaryLabel();
    private readonly Label _selectedObjectionLabel = CreateSecondaryLabel();
    private readonly Label _savedStatusLabel = CreateSecondaryLabel();
    private readonly Picker _categoryPicker = CreatePicker();
    private readonly Picker _outcomePicker = CreatePicker();
    private readonly Entry _leadSearch = CreateEntry();
    private readonly Entry _objectionSearch = CreateEntry();
    private readonly Editor _wordsEditor = new()
    {
        AutoSize = EditorAutoSizeOption.TextChanges,
        MinimumHeightRequest = 80,
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        PlaceholderColor = Color.FromArgb("#888888")
    };
    private readonly VerticalStackLayout _leadResults = new() { Spacing = 6 };
    private readonly VerticalStackLayout _objectionResults = new() { Spacing = 6 };
    private readonly VerticalStackLayout _pendingList = new() { Spacing = 8 };
    private readonly Button _clearLeadButton = CreateSecondaryButton();
    private readonly Button _newCategoryButton = CreateSecondaryButton();
    private readonly Button _addTypedObjectionButton = CreatePrimaryButton();
    private readonly Button _addToCallButton = CreatePrimaryButton();
    private readonly Button _saveCallButton = CreatePrimaryButton();
    private List<ClientCategory> _categories = new();
    private List<Client> _clients = new();
    private List<Objection> _objections = new();
    private readonly List<(Objection Objection, string Outcome, string Words)> _pending = new();
    private Objection? _selectedObjection;
    private Client? _linkedClient;
    private int? _selectedCategoryId;
    private string? _selectedOutcome = ObjectionOutcomes.Lost;
    private bool _updatingPickers;
    private bool _showSavedStatus;

    public LogObjectionsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _leadSearch.TextChanged += (_, _) => RenderLeadResults();
        _objectionSearch.TextChanged += (_, _) => RenderObjectionResults();
        _categoryPicker.SelectedIndexChanged += (_, _) =>
        {
            if (_updatingPickers) return;
            _selectedCategoryId = _categoryPicker.SelectedIndex > 0
                ? _categories[_categoryPicker.SelectedIndex - 1].Id
                : null;
        };
        _outcomePicker.SelectedIndexChanged += (_, _) =>
        {
            if (_updatingPickers) return;
            _selectedOutcome = _outcomePicker.SelectedIndex switch
            {
                0 => ObjectionOutcomes.Lost,
                1 => ObjectionOutcomes.Passed,
                _ => null
            };
            UpdateOutcomeState();
        };
        _clearLeadButton.Clicked += (_, _) =>
        {
            _linkedClient = null;
            _leadSearch.Text = "";
            RenderLeadSelection();
        };
        _newCategoryButton.Clicked += async (_, _) => await AddCategoryAsync();
        _addTypedObjectionButton.Clicked += async (_, _) => await AddTypedObjectionAsync();
        _addToCallButton.Clicked += (_, _) => AddPendingEvent();
        _saveCallButton.Clicked += async (_, _) => await SaveCallAsync();

        var categoryRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        categoryRow.Add(_categoryPicker, 0, 0);
        categoryRow.Add(_newCategoryButton, 1, 0);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Spacing = 14,
                Children =
                {
                    _leadTypeLabel,
                    categoryRow,
                    _linkLeadLabel,
                    _leadSearch,
                    _leadResults,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { _linkedLeadLabel, _clearLeadButton }
                    },
                    _objectionLabel,
                    _objectionSearch,
                    _objectionResults,
                    _addTypedObjectionButton,
                    _selectedObjectionLabel,
                    _outcomeLabel,
                    _outcomePicker,
                    _wordsLabel,
                    _wordsEditor,
                    _addToCallButton,
                    _pendingLabel,
                    _pendingList,
                    _saveCallButton,
                    _savedStatusLabel
                }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.LogObjectionsTitle;
        _leadTypeLabel.Text = AppStrings.LeadType;
        _linkLeadLabel.Text = AppStrings.LinkToLead;
        _objectionLabel.Text = AppStrings.ObjectionsTitle;
        _outcomeLabel.Text = AppStrings.Outcome;
        _wordsLabel.Text = AppStrings.WordsUsed;
        _pendingLabel.Text = AppStrings.PendingObjections;
        _leadSearch.Placeholder = AppStrings.SearchLeadsPlaceholder;
        _objectionSearch.Placeholder = AppStrings.ObjectionSearchPlaceholder;
        _wordsEditor.Placeholder = AppStrings.WordsUsedPlaceholder;
        _clearLeadButton.Text = AppStrings.ClearLeadLink;
        _newCategoryButton.Text = AppStrings.NewLeadType;
        _addToCallButton.Text = AppStrings.AddObjectionToCall;
        _saveCallButton.Text = AppStrings.SaveObjectionCall;
        _savedStatusLabel.Text = _showSavedStatus ? AppStrings.ObjectionCallSaved : "";
        PopulatePickers();
        RenderLeadSelection();
        RenderLeadResults();
        RenderObjectionResults();
        RenderPendingEvents();
        UpdateOutcomeState();
    }

    private async Task LoadAsync()
    {
        _categories = await _clientDb.GetCategoriesAsync(_username);
        _clients = await _clientDb.GetAllClientsForObjectionLinkAsync(_username);
        _objections = await _clientDb.GetObjectionsAsync(_username);
        ApplyLocalizedStrings();
    }

    private void PopulatePickers()
    {
        _updatingPickers = true;
        _categoryPicker.Items.Clear();
        _categoryPicker.Items.Add(AppStrings.NoLeadType);
        foreach (var category in _categories)
            _categoryPicker.Items.Add(category.Name);
        int categoryIndex = _selectedCategoryId.HasValue
            ? _categories.FindIndex(category => category.Id == _selectedCategoryId.Value) + 1
            : 0;
        _categoryPicker.SelectedIndex = categoryIndex < 0 ? 0 : categoryIndex;

        _outcomePicker.Items.Clear();
        _outcomePicker.Items.Add(AppStrings.Lost);
        _outcomePicker.Items.Add(AppStrings.Passed);
        _outcomePicker.SelectedIndex = _selectedOutcome switch
        {
            ObjectionOutcomes.Lost => 0,
            ObjectionOutcomes.Passed => 1,
            _ => -1
        };
        _updatingPickers = false;
    }

    private async Task AddCategoryAsync()
    {
        var created = await CategoryCreationFlow.RunAsync(
            this, _clientDb, _username);
        if (created == null) return;
        _selectedCategoryId = created.Id;
        _categories = await _clientDb.GetCategoriesAsync(_username);
        PopulatePickers();
    }

    private void RenderLeadResults()
    {
        _leadResults.Children.Clear();
        string query = _leadSearch.Text ?? "";
        if (string.IsNullOrWhiteSpace(query) || _linkedClient != null) return;

        foreach (var client in _clients.Where(client => ObjectionSearch.MatchesAny(
            query, client.Name, client.PhoneNumber, client.ClientNumber)))
        {
            var button = CreateResultButton(
                AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name);
            button.Clicked += (_, _) =>
            {
                _linkedClient = client;
                RenderLeadSelection();
                RenderLeadResults();
            };
            _leadResults.Children.Add(button);
        }
    }

    private void RenderLeadSelection()
    {
        _linkedLeadLabel.IsVisible = _linkedClient != null;
        _clearLeadButton.IsVisible = _linkedClient != null;
        _linkedLeadLabel.Text = _linkedClient == null
            ? ""
            : AppStrings.LinkedLead(AppStrings.PrivacyMode
                ? AppStrings.Mask(_linkedClient.Name)
                : _linkedClient.Name);
    }

    private void RenderObjectionResults()
    {
        _objectionResults.Children.Clear();
        string query = _objectionSearch.Text ?? "";
        foreach (var objection in _objections.Where(objection =>
            ObjectionSearch.Matches(objection.Text, query)))
        {
            var button = CreateResultButton(objection.Text);
            button.Clicked += (_, _) => SelectObjection(objection);
            _objectionResults.Children.Add(button);
        }

        bool hasTypedText = !string.IsNullOrWhiteSpace(query);
        bool hasExactMatch = _objections.Any(objection =>
            string.Equals(objection.Text.Trim(), query.Trim(), StringComparison.OrdinalIgnoreCase));
        _addTypedObjectionButton.IsVisible = hasTypedText && !hasExactMatch;
        _addTypedObjectionButton.IsEnabled = hasTypedText;
        _addTypedObjectionButton.Text = AppStrings.AddTypedObjection(query);
    }

    private async Task AddTypedObjectionAsync()
    {
        string text = _objectionSearch.Text ?? "";
        if (string.IsNullOrWhiteSpace(text)) return;
        var objection = await _clientDb.AddObjectionAsync(_username, text);
        _objections = await _clientDb.GetObjectionsAsync(_username);
        SelectObjection(objection);
        RenderObjectionResults();
    }

    private void SelectObjection(Objection objection)
    {
        _selectedObjection = objection;
        _selectedObjectionLabel.Text = AppStrings.SelectedObjection(objection.Text);
        _selectedObjectionLabel.IsVisible = true;
        UpdateAddButton();
    }

    private void UpdateOutcomeState()
    {
        bool passed = _selectedOutcome == ObjectionOutcomes.Passed;
        _wordsLabel.IsVisible = passed;
        _wordsEditor.IsVisible = passed;
        UpdateAddButton();
    }

    private void UpdateAddButton() => SetActionButtonState(
        _addToCallButton,
        _selectedObjection != null && _selectedOutcome != null);

    private void AddPendingEvent()
    {
        if (_selectedObjection == null || _selectedOutcome == null) return;
        _pending.Add((
            _selectedObjection,
            _selectedOutcome,
            _selectedOutcome == ObjectionOutcomes.Passed ? _wordsEditor.Text ?? "" : ""));
        _selectedObjection = null;
        _selectedOutcome = ObjectionOutcomes.Lost;
        _objectionSearch.Text = "";
        _wordsEditor.Text = "";
        _selectedObjectionLabel.IsVisible = false;
        PopulatePickers();
        UpdateOutcomeState();
        RenderPendingEvents();
    }

    private void RenderPendingEvents()
    {
        _pendingList.Children.Clear();
        foreach (var pending in _pending)
        {
            string outcome = pending.Outcome == ObjectionOutcomes.Lost
                ? AppStrings.Lost
                : AppStrings.Passed;
            _pendingList.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#24243A"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(10),
                HasShadow = false,
                Content = new Label
                {
                    Text = AppStrings.PendingObjection(
                        pending.Objection.Text, outcome, pending.Words),
                    TextColor = Colors.White
                }
            });
        }
        SetActionButtonState(_saveCallButton, _pending.Count > 0);
    }

    private async Task SaveCallAsync()
    {
        if (_pending.Count == 0) return;
        await _clientDb.SaveObjectionCallAsync(
            _username,
            _selectedCategoryId,
            _linkedClient?.Id,
            _pending.Select(pending => new PendingObjectionEvent(
                pending.Objection.Id,
                pending.Outcome,
                pending.Words)).ToList());
        ResetForNextCall();
    }

    private void ResetForNextCall()
    {
        _pending.Clear();
        _selectedObjection = null;
        _selectedOutcome = ObjectionOutcomes.Lost;
        _selectedCategoryId = null;
        _linkedClient = null;
        _leadSearch.Text = "";
        _objectionSearch.Text = "";
        _wordsEditor.Text = "";
        _selectedObjectionLabel.IsVisible = false;
        _showSavedStatus = true;
        ApplyLocalizedStrings();
    }

    private static Label CreateHeading() => new()
    {
        FontSize = 17,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White
    };

    private static Label CreateSecondaryLabel() => new()
    {
        FontSize = 14,
        TextColor = Color.FromArgb("#90CAF9"),
        VerticalTextAlignment = TextAlignment.Center
    };

    private static Entry CreateEntry() => new()
    {
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        PlaceholderColor = Color.FromArgb("#888888")
    };

    private static Picker CreatePicker() => new()
    {
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        TitleColor = Color.FromArgb("#AAAAAA")
    };

    private static Button CreatePrimaryButton()
    {
        var button = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8
        };
        VisualStateManager.SetVisualStateGroups(button, new VisualStateGroupList
        {
            new VisualStateGroup
            {
                Name = "CommonStates",
                States =
                {
                    new VisualState
                    {
                        Name = "Normal",
                        Setters =
                        {
                            new Setter { Property = Button.BackgroundColorProperty, Value = Color.FromArgb("#1565C0") },
                            new Setter { Property = Button.TextColorProperty, Value = Colors.White },
                            new Setter { Property = VisualElement.OpacityProperty, Value = 1.0 }
                        }
                    },
                    new VisualState
                    {
                        Name = "Disabled",
                        Setters =
                        {
                            new Setter { Property = Button.BackgroundColorProperty, Value = Color.FromArgb("#30303A") },
                            new Setter { Property = Button.TextColorProperty, Value = Color.FromArgb("#888888") },
                            new Setter { Property = VisualElement.OpacityProperty, Value = 0.7 }
                        }
                    }
                }
            }
        });
        return button;
    }

    private static Button CreateSecondaryButton() => new()
    {
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 8
    };

    private static Button CreateResultButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb("#24243A"),
        TextColor = Colors.White,
        CornerRadius = 8,
        HorizontalOptions = LayoutOptions.Fill
    };

    private static void SetActionButtonState(Button button, bool isEnabled)
    {
        button.IsEnabled = isEnabled;
        button.BackgroundColor = isEnabled
            ? Color.FromArgb("#1565C0")
            : Color.FromArgb("#30303A");
        button.TextColor = isEnabled
            ? Colors.White
            : Color.FromArgb("#888888");
        button.Opacity = isEnabled ? 1 : 0.7;
    }
}
