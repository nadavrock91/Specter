using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LookoutsPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Button _addButton;
    private readonly VerticalStackLayout _list = new() { Spacing = 10 };
    private List<LookoutSummary> _summaries = new();
    private bool _isActionRunning;

    public LookoutsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _addButton = CreatePrimaryButton();
        _addButton.Clicked += async (_, _) =>
        {
            if (_isActionRunning) return;
            _isActionRunning = true;
            try
            {
                if (await LookoutFlow.CreateAsync(this, _clientDb, _username) != null)
                    await LoadAsync();
            }
            finally
            {
                _isActionRunning = false;
            }
        };

        var listScroll = new ScrollView { Content = _list };
        var pageGrid = new Grid
        {
            Padding = new Thickness(16),
            RowSpacing = 12,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        pageGrid.Add(_addButton, 0, 0);
        pageGrid.Add(listScroll, 0, 1);
        Content = pageGrid;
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

    private async Task LoadAsync()
    {
        _summaries = await _clientDb.GetLookoutSummariesAsync(_username);
        Render();
    }

    private void Render()
    {
        _list.Children.Clear();
        if (_summaries.Count == 0)
        {
            _list.Children.Add(new Label
            {
                Text = AppStrings.NoLookouts,
                TextColor = Color.FromArgb("#AAAAAA"),
                HorizontalOptions = LayoutOptions.Center
            });
            return;
        }

        foreach (var summary in _summaries)
        {
            var nameLabel = new Label
            {
                Text = summary.Lookout.Name,
                TextColor = Colors.White,
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.WordWrap
            };
            var countLabel = new Label
            {
                Text = AppStrings.LookoutLeadCount(summary.LeadCount),
                TextColor = Color.FromArgb("#90CAF9")
            };
            var editName = CreateSmallButton(AppStrings.Rename);
            editName.Clicked += async (_, _) => await RenameAsync(summary.Lookout);
            var editDescription = CreateSmallButton(AppStrings.EditDescription);
            editDescription.Clicked += async (_, _) => await EditDescriptionAsync(summary.Lookout);
            var up = CreateSmallButton(AppStrings.MoveUp);
            up.Clicked += async (_, _) => await MoveAsync(summary.Lookout, -1);
            var down = CreateSmallButton(AppStrings.MoveDown);
            down.Clicked += async (_, _) => await MoveAsync(summary.Lookout, 1);
            var delete = CreateSmallButton(AppStrings.Delete);
            delete.Clicked += async (_, _) => await DeleteAsync(summary);

            var card = new Frame
            {
                BackgroundColor = Color.FromArgb("#24243A"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(12),
                HasShadow = false,
                Content = new VerticalStackLayout
                {
                    Spacing = 7,
                    Children =
                    {
                        nameLabel,
                        countLabel,
                        new FlexLayout
                        {
                            Direction = FlexDirection.Row,
                            Wrap = FlexWrap.Wrap,
                            JustifyContent = FlexJustify.Start,
                            AlignItems = FlexAlignItems.Center,
                            Children = { up, down, editName, editDescription, delete }
                        }
                    }
                }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await DiagnosticNavigation.PushAsync(Navigation,
                new LookoutDetailPage(_clientDb, _username, summary.Lookout));
            card.GestureRecognizers.Add(tap);
            _list.Children.Add(card);
        }
    }

    private async Task RenameAsync(Lookout lookout)
    {
        string? name = await DisplayPromptAsync(
            AppStrings.RenameLookout,
            AppStrings.LookoutNamePrompt,
            AppStrings.Save,
            AppStrings.Cancel,
            initialValue: lookout.Name);
        if (string.IsNullOrWhiteSpace(name)) return;
        await _clientDb.UpdateLookoutAsync(
            lookout.Id, _username, name, lookout.Description);
        await LoadAsync();
    }

    private async Task EditDescriptionAsync(Lookout lookout)
    {
        string? description = await DisplayPromptAsync(
            AppStrings.LookoutDescriptionTitle,
            AppStrings.LookoutDescriptionPrompt,
            AppStrings.Save,
            AppStrings.Cancel,
            initialValue: lookout.Description);
        if (description == null) return;
        await _clientDb.UpdateLookoutAsync(
            lookout.Id, _username, lookout.Name, description);
        await LoadAsync();
    }

    private async Task MoveAsync(Lookout lookout, int direction)
    {
        await _clientDb.MoveLookoutAsync(lookout.Id, _username, direction);
        await LoadAsync();
    }

    private async Task DeleteAsync(LookoutSummary summary)
    {
        if (summary.LeadCount > 0)
        {
            bool confirmed = await DisplayAlert(
                AppStrings.DeleteLookoutTitle,
                AppStrings.DeleteLookoutMessage(summary.Lookout.Name, summary.LeadCount),
                AppStrings.Delete,
                AppStrings.Cancel);
            if (!confirmed) return;
        }
        await _clientDb.DeleteLookoutAsync(summary.Lookout.Id, _username);
        await LoadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.LookoutsTitle;
        _addButton.Text = AppStrings.AddLookout;
        Render();
    }

    private static Button CreatePrimaryButton() => new()
    {
        BackgroundColor = Color.FromArgb("#1565C0"),
        TextColor = Colors.White,
        CornerRadius = 8,
        HeightRequest = 46
    };

    private static Button CreateSmallButton(string text) => new()
    {
        Text = text,
        FontSize = 11,
        HeightRequest = 32,
        Margin = new Thickness(3),
        Padding = new Thickness(8, 0),
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 6
    };
}

public sealed class LookoutDetailPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Lookout _lookout;
    private readonly Label _descriptionLabel;
    private readonly Button _addLeadsButton;
    private readonly Button _triggerButton;
    private readonly VerticalStackLayout _list = new() { Spacing = 10 };
    private readonly LeadSelectionBar _selection;
    private List<Client> _clients = new();
    private bool _isActionRunning;

    public LookoutDetailPage(
        ClientDatabaseService clientDb,
        string username,
        Lookout lookout)
    {
        _clientDb = clientDb;
        _username = username;
        _lookout = lookout;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _selection = new LeadSelectionBar(Render,
            clients => BulkArchivePage.RunAsync(Navigation, _clientDb, clients),
            clients => BulkPostponePage.RunAsync(Navigation, _clientDb, clients), LoadAsync);

        _descriptionLabel = new Label
        {
            TextColor = Color.FromArgb("#CCCCCC"),
            FontSize = 14,
            LineBreakMode = LineBreakMode.WordWrap
        };
        _addLeadsButton = new Button
        {
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            FontAttributes = FontAttributes.Bold
        };
        _addLeadsButton.Clicked += async (_, _) => await AddLeadsAsync();
        _triggerButton = new Button
        {
            BackgroundColor = Color.FromArgb("#2E7D32"),
            TextColor = Colors.White,
            CornerRadius = 8,
            HeightRequest = 48,
            FontAttributes = FontAttributes.Bold
        };
        _triggerButton.Clicked += async (_, _) => await TriggerAsync();

        var topActions = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        topActions.Add(_addLeadsButton, 0, 0);
        topActions.Add(_triggerButton, 1, 0);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 12,
                Children = { _descriptionLabel, topActions, _selection, _list }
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

    private async Task LoadAsync()
    {
        _clients = await _clientDb.GetLookoutClientsAsync(_lookout.Id, _username);
        _selection.ClearSelection(false);
        Render();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    private void Render()
    {
        _descriptionLabel.Text = string.IsNullOrWhiteSpace(_lookout.Description)
            ? AppStrings.NoLookoutDescription
            : _lookout.Description;
        _addLeadsButton.Text = AppStrings.AddLeadsToLookout;
        _triggerButton.Text = AppStrings.TriggerLookout;
        _triggerButton.IsEnabled = _clients.Count > 0;
        _triggerButton.Opacity = _clients.Count > 0 ? 1 : 0.6;
        _list.Children.Clear();
        _selection.SetCandidates(_clients);
        if (_clients.Count == 0)
        {
            _list.Children.Add(new Label
            {
                Text = AppStrings.NoLookoutLeads,
                TextColor = Color.FromArgb("#AAAAAA"),
                HorizontalOptions = LayoutOptions.Center
            });
            return;
        }

        foreach (var client in _clients)
        {
            var card = (Frame)CreateClientCard(client);
            _selection.ConfigureCard(card, client);
            _list.Children.Add(card);
        }
    }

    private View CreateClientCard(Client client)
    {
        DateTime addedDate = (client.LookoutAddedAt ?? DateTime.UtcNow).ToLocalTime().Date;
        int waitingDays = Math.Max(0, (DateTime.Today - addedDate).Days);
        var content = new VerticalStackLayout { Spacing = 5 };
        content.Children.Add(new MustCallControl(client, LoadAsync));
        content.Children.Add(new LeadLabelControl(client, LoadAsync));
        content.Children.Add(new Label
        {
            Text = client.Title,
            TextColor = Colors.White,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold
        });
        content.Children.Add(new Label
        {
            Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
            TextColor = Colors.White
        });
        content.Children.Add(AppLayout.KeepLeftToRight(new Label
        {
            Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.PhoneNumber) : client.PhoneNumber,
            TextColor = Color.FromArgb("#90CAF9")
        }));
        if (!string.IsNullOrWhiteSpace(client.ClientNumber))
        {
            content.Children.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = AppStrings.PrivacyMode
                    ? AppStrings.Mask(client.ClientNumber)
                    : client.ClientNumber,
                TextColor = Color.FromArgb("#CCCCCC")
            }));
        }
        if (!string.IsNullOrWhiteSpace(client.Notes))
        {
            content.Children.Add(new Label
            {
                Text = client.Notes,
                TextColor = Color.FromArgb("#CCCCCC"),
                LineBreakMode = LineBreakMode.WordWrap
            });
        }
        content.Children.Add(new Label
        {
            Text = AppStrings.LookoutWaitingDays(waitingDays),
            TextColor = Color.FromArgb("#FFD54F")
        });
        if (!string.IsNullOrWhiteSpace(client.LookoutNote))
        {
            content.Children.Add(new Label
            {
                Text = AppStrings.LookoutNote(client.LookoutNote),
                TextColor = Color.FromArgb("#CCCCCC"),
                LineBreakMode = LineBreakMode.WordWrap
            });
        }

        var postpone = CreateActionButton(AppStrings.Postpone, "#1565C0");
        postpone.Clicked += async (_, _) => await RunActionAsync(async () =>
        {
            if (await PostponeFlow.RunAsync(this, _clientDb, client))
                await LoadAsync();
        });
        var remove = CreateActionButton(AppStrings.RemoveFromLookout, "#424242");
        remove.Clicked += async (_, _) => await RunActionAsync(async () =>
        {
            await _clientDb.RemoveClientFromLookoutAsync(client.Id, _username);
            await LoadAsync();
        });
        var archive = CreateActionButton(AppStrings.Archive, "#424242");
        archive.Clicked += async (_, _) => await RunActionAsync(async () =>
        {
            if (await ArchiveFlow.RunAsync(this, _clientDb, client))
                await LoadAsync();
        });
        var move = CreateActionButton(AppStrings.MoveToLookout, "#424242");
        move.Clicked += async (_, _) => await RunActionAsync(async () =>
        {
            if (await LookoutFlow.RunAsync(
                this, _clientDb, client, excludedLookoutId: _lookout.Id))
                await LoadAsync();
        });

        content.Children.Add(new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.End,
            AlignItems = FlexAlignItems.Center,
            Children = { postpone, remove, archive, move }
        });
        var card = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = content
        };
        MustCallVisuals.ApplyCard(card, client);
        return card;
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        try
        {
            await action();
        }
        finally
        {
            _isActionRunning = false;
        }
    }

    private async Task TriggerAsync()
    {
        await RunActionAsync(async () =>
        {
            int count = _clients.Count;
            if (count == 0) return;
            bool confirmed = await DisplayAlert(
                AppStrings.TriggerLookoutTitle,
                AppStrings.TriggerLookoutMessage(count),
                AppStrings.Continue,
                AppStrings.Cancel);
            if (!confirmed) return;

            DateTime? date = await FollowUpDatePickerPage.PickAsync(
                Navigation,
                () => AppStrings.PickDate);
            if (date == null) return;
            await _clientDb.TriggerLookoutAsync(
                _lookout.Id, _username, date.Value);
            await LoadAsync();
        });
    }

    private async Task AddLeadsAsync()
    {
        await RunActionAsync(async () =>
        {
            bool added = await LookoutLeadPickerPage.PickAsync(
                Navigation, _clientDb, _username, _lookout);
            if (added)
                await LoadAsync();
        });
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _lookout.Name;
        _selection.ApplyLocalizedStrings();
        Render();
    }

    private static Button CreateActionButton(string text, string color) => new()
    {
        Text = text,
        FontSize = 11,
        HeightRequest = 32,
        Margin = new Thickness(3),
        Padding = new Thickness(8, 0),
        BackgroundColor = Color.FromArgb(color),
        TextColor = Colors.White,
        CornerRadius = 6
    };
}
