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
    private readonly Label _responseLabel = CreateHeading();
    private readonly Label _outcomeLabel = CreateHeading();
    private readonly Label _pendingLabel = CreateHeading();
    private readonly Label _linkedLeadLabel = CreateSecondaryLabel();
    private readonly Label _selectedObjectionLabel = CreateSecondaryLabel();
    private readonly Label _objectionSelectionHint = CreateSecondaryLabel();
    private readonly Label _selectedResponseLabel = CreateSecondaryLabel();
    private readonly Label _addToCallHint = CreateHintLabel();
    private readonly Label _savedStatusLabel = CreateSecondaryLabel();
    private readonly Picker _categoryPicker = CreatePicker();
    private readonly Entry _leadSearch = CreateEntry();
    private readonly Entry _objectionSearch = CreateEntry();
    private readonly Entry _responseSearch = CreateEntry();
    private readonly VerticalStackLayout _leadResults = new() { Spacing = 6 };
    private readonly VerticalStackLayout _objectionResults = new() { Spacing = 6 };
    private readonly VerticalStackLayout _responseResults = new() { Spacing = 6 };
    private readonly VerticalStackLayout _pendingList = new() { Spacing = 8 };
    private readonly Button _clearLeadButton = CreateSecondaryButton();
    private readonly Button _newCategoryButton = CreateSecondaryButton();
    private readonly Button _addTypedObjectionButton = CreatePrimaryButton();
    private readonly Button _addTypedResponseButton = CreatePrimaryButton();
    private readonly Button _workedButton = CreateOutcomeButton();
    private readonly Button _didntWorkButton = CreateOutcomeButton();
    private readonly Button _addToCallButton = CreatePrimaryButton();
    private readonly Button _saveCallButton = CreatePrimaryButton();
    private List<ClientCategory> _categories = new();
    private List<Client> _clients = new();
    private List<Objection> _objections = new();
    private List<ObjectionResponse> _responses = new();
    private readonly List<(Objection Objection, ObjectionResponse Response, string Outcome)> _pending = new();
    private Objection? _selectedObjection;
    private ObjectionResponse? _selectedResponse;
    private Client? _linkedClient;
    private int? _selectedCategoryId;
    private string? _selectedOutcome;
    private bool _updatingPickers;
    private bool _showSavedStatus;
    private bool _isSavingCall;

    public LogObjectionsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _leadSearch.TextChanged += (_, _) => RenderLeadResults();
        _objectionSearch.TextChanged += (_, _) => RenderObjectionResults();
        _responseSearch.TextChanged += (_, _) => RenderResponseResults();
        _categoryPicker.SelectedIndexChanged += (_, _) =>
        {
            if (_updatingPickers) return;
            _selectedCategoryId = _categoryPicker.SelectedIndex > 0
                ? _categories[_categoryPicker.SelectedIndex - 1].Id
                : null;
        };
        _workedButton.Clicked += (_, _) => SelectOutcome(ObjectionOutcomes.Passed);
        _didntWorkButton.Clicked += (_, _) => SelectOutcome(ObjectionOutcomes.Lost);
        _clearLeadButton.Clicked += (_, _) =>
        {
            _linkedClient = null;
            _leadSearch.Text = "";
            RenderLeadSelection();
        };
        _newCategoryButton.Clicked += async (_, _) => await AddCategoryAsync();
        _addTypedObjectionButton.Clicked += async (_, _) => await AddTypedObjectionAsync();
        _addTypedResponseButton.Clicked += async (_, _) => await AddTypedResponseAsync();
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

        var outcomeRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        outcomeRow.Add(_workedButton, 0, 0);
        outcomeRow.Add(_didntWorkButton, 1, 0);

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
                    _objectionSelectionHint,
                    _objectionResults,
                    _addTypedObjectionButton,
                    _selectedObjectionLabel,
                    _responseLabel,
                    _responseSearch,
                    _responseResults,
                    _addTypedResponseButton,
                    _selectedResponseLabel,
                    _outcomeLabel,
                    outcomeRow,
                    _addToCallButton,
                    _addToCallHint,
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
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.LogObjectionsTitle;
        _leadTypeLabel.Text = AppStrings.LeadType;
        _linkLeadLabel.Text = AppStrings.LinkToLead;
        _objectionLabel.Text = AppStrings.ObjectionsTitle;
        _responseLabel.Text = AppStrings.Response;
        _outcomeLabel.Text = AppStrings.Outcome;
        _pendingLabel.Text = AppStrings.PendingObjections;
        _leadSearch.Placeholder = AppStrings.SearchLeadsPlaceholder;
        _objectionSearch.Placeholder = AppStrings.ObjectionSearchPlaceholder;
        _responseSearch.Placeholder = AppStrings.ResponseSearchPlaceholder;
        _objectionSelectionHint.Text = AppStrings.TapObjectionToSelect;
        _clearLeadButton.Text = AppStrings.ClearLeadLink;
        _newCategoryButton.Text = AppStrings.NewLeadType;
        _workedButton.Text = AppStrings.Worked;
        _didntWorkButton.Text = AppStrings.DidntWork;
        _addToCallButton.Text = AppStrings.AddObjectionToCall;
        _saveCallButton.Text = AppStrings.SaveObjectionCall;
        _savedStatusLabel.Text = _showSavedStatus ? AppStrings.ObjectionCallSaved : "";
        PopulatePickers();
        RenderLeadSelection();
        RenderLeadResults();
        RenderObjectionResults();
        RenderResponseResults();
        RenderPendingEvents();
        UpdateOutcomeButtons();
        UpdateAddButton();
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
            var style = MustCallVisuals.Resolve(client, Color.FromArgb("#24243A"), Colors.White);
            button.BackgroundColor = style.Fill;
            button.TextColor = style.Font;
            button.BorderColor = style.Border;
            button.BorderWidth = style.BorderWidth;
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
            button.Clicked += async (_, _) => await SelectObjectionAsync(objection);
            _objectionResults.Children.Add(button);
        }

        bool hasTypedText = !string.IsNullOrWhiteSpace(query);
        bool hasExactMatch = _objections.Any(objection =>
            ObjectionSearch.IsExactMatch(objection.Text, query));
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
        await SelectObjectionAsync(objection);
        RenderObjectionResults();
    }

    private async Task SelectObjectionAsync(Objection objection)
    {
        _selectedObjection = objection;
        _selectedResponse = null;
        _selectedOutcome = null;
        _responseSearch.Text = "";
        UpdateOutcomeButtons();
        UpdateAddButton();
        _responses = await _clientDb.GetObjectionResponsesAsync(_username, objection.Id);
        _selectedObjectionLabel.Text = AppStrings.SelectedObjection(objection.Text);
        _selectedObjectionLabel.IsVisible = true;
        _selectedResponseLabel.IsVisible = false;
        RenderResponseResults();
        UpdateOutcomeButtons();
        UpdateAddButton();
    }

    private void RenderResponseResults()
    {
        _responseResults.Children.Clear();
        bool hasObjection = _selectedObjection != null;
        _responseSearch.IsEnabled = hasObjection;
        string query = _responseSearch.Text ?? "";
        foreach (var response in _responses.Where(response =>
            ObjectionSearch.Matches(response.Text, query)))
        {
            var button = CreateResultButton(response.Text);
            button.Clicked += (_, _) => SelectResponse(response);
            _responseResults.Children.Add(button);
        }

        bool hasTypedText = hasObjection && !string.IsNullOrWhiteSpace(query);
        bool hasExactMatch = _responses.Any(response =>
            ObjectionSearch.IsExactMatch(response.Text, query));
        _addTypedResponseButton.IsVisible = hasTypedText && !hasExactMatch;
        _addTypedResponseButton.IsEnabled = hasTypedText;
        _addTypedResponseButton.Text = AppStrings.AddTypedResponse(query);
    }

    private async Task AddTypedResponseAsync()
    {
        if (_selectedObjection == null) return;
        string text = _responseSearch.Text ?? "";
        if (string.IsNullOrWhiteSpace(text)) return;
        var response = await _clientDb.AddObjectionResponseAsync(
            _username, _selectedObjection.Id, text);
        _responses = await _clientDb.GetObjectionResponsesAsync(
            _username, _selectedObjection.Id);
        SelectResponse(response);
        RenderResponseResults();
    }

    private void SelectResponse(ObjectionResponse response)
    {
        _selectedResponse = response;
        _selectedResponseLabel.Text = AppStrings.SelectedResponse(response.Text);
        _selectedResponseLabel.IsVisible = true;
        UpdateAddButton();
    }

    private void SelectOutcome(string outcome)
    {
        _selectedOutcome = outcome;
        UpdateOutcomeButtons();
        UpdateAddButton();
    }

    private void UpdateOutcomeButtons()
    {
        SetOutcomeButtonState(
            _workedButton,
            _selectedOutcome == ObjectionOutcomes.Passed,
            Color.FromArgb("#2E7D32"));
        SetOutcomeButtonState(
            _didntWorkButton,
            _selectedOutcome == ObjectionOutcomes.Lost,
            Color.FromArgb("#C62828"));
    }

    private void UpdateAddButton()
    {
        bool hasObjection = _selectedObjection != null;
        bool hasResponse = _selectedResponse != null;
        bool hasOutcome = _selectedOutcome != null;
        bool canAdd = hasObjection && hasResponse && hasOutcome;
        SetActionButtonState(_addToCallButton, canAdd);
        _addToCallHint.IsVisible = !canAdd;
        _addToCallHint.Text = canAdd
            ? ""
            : AppStrings.MissingObjectionLogFields(
                !hasObjection,
                !hasResponse,
                !hasOutcome);
    }

    private void AddPendingEvent()
    {
        var objection = _selectedObjection;
        var response = _selectedResponse;
        string? outcome = _selectedOutcome;
        if (objection == null || response == null || outcome == null) return;
        _pending.Add((
            objection,
            response,
            outcome));
        _selectedObjection = null;
        _selectedResponse = null;
        _responses.Clear();
        _selectedOutcome = null;
        _objectionSearch.Text = "";
        _responseSearch.Text = "";
        _selectedObjectionLabel.IsVisible = false;
        _selectedResponseLabel.IsVisible = false;
        UpdateOutcomeButtons();
        UpdateAddButton();
        RenderPendingEvents();
    }

    private void RenderPendingEvents()
    {
        _pendingList.Children.Clear();
        foreach (var pending in _pending)
        {
            string outcome = pending.Outcome == ObjectionOutcomes.Lost
                ? AppStrings.DidntWork
                : AppStrings.Worked;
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
                        pending.Objection.Text,
                        pending.Response.Text,
                        outcome),
                    TextColor = Colors.White
                }
            });
        }
        SetActionButtonState(_saveCallButton, _pending.Count > 0);
    }

    private async Task SaveCallAsync()
    {
        if (_pending.Count == 0 || _isSavingCall) return;
        _isSavingCall = true;
        _saveCallButton.IsEnabled = false;
        try
        {
            await _clientDb.SaveObjectionCallAsync(
                _username,
                _selectedCategoryId,
                _linkedClient?.Id,
                _pending.Select(pending => new PendingObjectionEvent(
                    pending.Objection.Id,
                    pending.Response.Id,
                    pending.Outcome,
                    pending.Response.Text)).ToList());
            ResetForNextCall();
        }
        finally
        {
            _isSavingCall = false;
            SetActionButtonState(_saveCallButton, _pending.Count > 0);
        }
    }

    private void ResetForNextCall()
    {
        _pending.Clear();
        _selectedObjection = null;
        _selectedResponse = null;
        _responses.Clear();
        _selectedOutcome = null;
        _selectedCategoryId = null;
        _linkedClient = null;
        _leadSearch.Text = "";
        _objectionSearch.Text = "";
        _responseSearch.Text = "";
        _selectedObjectionLabel.IsVisible = false;
        _selectedResponseLabel.IsVisible = false;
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

    private static Label CreateHintLabel() => new()
    {
        FontSize = 13,
        TextColor = Color.FromArgb("#AAAAAA")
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

    private static Button CreateOutcomeButton() => new()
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

    private static void SetOutcomeButtonState(
        Button button,
        bool isSelected,
        Color selectedColor)
    {
        button.BackgroundColor = isSelected
            ? selectedColor
            : Color.FromArgb("#424242");
        button.TextColor = isSelected
            ? Colors.White
            : Color.FromArgb("#BDBDBD");
        button.FontAttributes = isSelected
            ? FontAttributes.Bold
            : FontAttributes.None;
        button.Opacity = isSelected ? 1 : 0.75;
    }
}
