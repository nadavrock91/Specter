using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class MustCallVisuals
{
    public static Color HighlightBackground { get; } = Color.FromArgb("#FFD54F");
    public static Color HighlightForeground { get; } = Color.FromArgb("#212121");

    public static (Color Fill, Color Font, Color Border, int BorderWidth) Resolve(
        Client client, Color defaultFill, Color defaultFont)
    {
        var label = LeadLabelService.Resolve(client.LabelId);
        var fill = label == null
            ? client.IsMustCall ? HighlightBackground : defaultFill
            : Color.FromArgb(label.FillColor);
        var font = label == null
            ? client.IsMustCall ? HighlightForeground : defaultFont
            : Color.FromArgb(label.FontColor);
        return (fill, font, client.IsMustCall ? HighlightBackground : Colors.Transparent,
            client.IsMustCall && label != null ? 4 : 0);
    }

    public static void ApplyCard(Frame card, Client client, bool selected = false)
    {
        var label = LeadLabelService.Resolve(client.LabelId);
        if (label == null) return;
        var fill = Color.FromArgb(label.FillColor);
        var font = Color.FromArgb(label.FontColor);
        ApplyLabels(card.Content, font);
        if (client.IsMustCall)
        {
            if (card.Content is Frame existingInner && card.BackgroundColor == HighlightBackground)
            {
                existingInner.BackgroundColor = fill;
                return;
            }
            View content = card.Content;
            card.Content = null;
            var inner = new Frame
            {
                BackgroundColor = fill, BorderColor = Colors.Transparent,
                CornerRadius = Math.Max(0, card.CornerRadius - 4),
                Padding = card.Padding, HasShadow = false, Content = content
            };
            card.Content = inner;
            card.Padding = new Thickness(4);
            card.BackgroundColor = HighlightBackground;
            card.BorderColor = HighlightBackground;
        }
        else
        {
            card.BackgroundColor = fill;
            card.BorderColor = selected ? Color.FromArgb("#42A5F5") : Color.FromArgb("#424242");
        }
    }

    private static void ApplyLabels(View? view, Color color)
    {
        if (view is Label label && view is not MustCallBadge) label.TextColor = color;
        if (view is Layout layout)
            foreach (var child in layout.Children.OfType<View>()) ApplyLabels(child, color);
        if (view is ContentView content) ApplyLabels(content.Content as View, color);
    }
}

public sealed class MustCallBadge : Label
{
    public MustCallBadge(Client client)
    {
        Text = AppStrings.MustCallTitle;
        IsVisible = client.IsMustCall;
        TextColor = MustCallVisuals.HighlightBackground;
        BackgroundColor = MustCallVisuals.HighlightForeground;
        Padding = new Thickness(3, 1);
        FontAttributes = FontAttributes.Bold;
        FontSize = 12;
    }
}

public sealed class LeadLabelControl : ContentView
{
    private readonly Client _client;
    private readonly Func<Task>? _afterChange;
    private readonly Button _button;

    public LeadLabelControl(Client client, Func<Task>? afterChange = null)
    {
        _client = client;
        _afterChange = afterChange;
        _button = new Button { FontSize = 10, HeightRequest = 28,
            Padding = new Thickness(6, 0), BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White, HorizontalOptions = LayoutOptions.Start };
        _button.Clicked += PickAsync;
        Content = _button;
        ApplyText();
    }

    private async void PickAsync(object? sender, EventArgs e)
    {
        var page = Shell.Current?.CurrentPage;
        var db = MauiProgram.AppServices?.GetService(typeof(ClientDatabaseService)) as ClientDatabaseService;
        if (page == null || db == null) return;
        _button.IsEnabled = false;
        try
        {
            var service = new LeadLabelService(db);
            var choice = await LeadLabelFlow.PickAsync(page, service,
                new StylePresetService(db), _client.Username, includeNoLabel: true);
            if (choice.Cancelled) return;
            int? id = choice.Label?.Id;
            await service.SetForLeadsAsync(_client.Username, [_client.Id], id);
            _client.LabelId = id;
            ApplyText();
            if (_afterChange != null) await _afterChange();
        }
        finally { _button.IsEnabled = true; }
    }

    private void ApplyText() => _button.Text = LeadLabelService.Resolve(_client.LabelId)?.Name
        ?? AppStrings.NoLabel;
}

public static class LeadLabelFilter
{
    // Label IDs are positive; zero identifies leads without a label.
    public const int NoLabel = 0;
    private static string _username = "";
    private static int? _selectedId;

    public static int? Selected(string username)
    {
        if (_username != username)
        {
            _username = username;
            _selectedId = null;
        }
        return _selectedId;
    }

    public static void Select(string username, int? id) => _selectedId = Selected(username) == id ? null : id;
    public static void Clear(string username) { Selected(username); _selectedId = null; }
    public static bool Matches(Client client) => Selected(client.Username) switch
    {
        null => true,
        NoLabel => !client.LabelId.HasValue,
        int id => client.LabelId == id
    };
}

public sealed class LeadLabelLegend : ContentView
{
    private readonly string _username;
    private readonly Action _changed;
    private readonly FlexLayout _swatches = new() { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap };

    public LeadLabelLegend(string username, Action changed)
    { _username = username; _changed = changed; Content = _swatches; }

    public void SetClients(IEnumerable<Client> clients)
    {
        _swatches.Children.Clear();
        var pageClients = clients.ToList();
        var labels = pageClients.Select(c => LeadLabelService.Resolve(c.LabelId))
            .OfType<LeadColorLabel>().DistinctBy(label => label.Id)
            .OrderBy(label => label.SortOrder).ToList();
        AddSwatch(AppStrings.AllLeadTypes, null, "#424242", "#FFFFFF");
        AddSwatch(AppStrings.NoLabel, LeadLabelFilter.NoLabel, "#2A2A3E", "#FFFFFF");
        foreach (var label in labels)
        {
            var group = new HorizontalStackLayout { Spacing = 0 };
            group.Children.Add(AddSwatch(label.Name, label.Id, label.FillColor, label.FontColor));
            if (!string.IsNullOrWhiteSpace(label.Meaning))
            {
                var info = new Button { Text = AppStrings.LabelMeaningInfo, FontSize = 11,
                    HeightRequest = 28, Padding = new Thickness(4, 0),
                    BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
                info.Clicked += async (_, _) =>
                { var page = Shell.Current?.CurrentPage;
                    if (page != null) await page.DisplayAlert(label.Name, label.Meaning, AppStrings.Ok); };
                group.Children.Add(info);
            }
            _swatches.Children.Add(group);
        }
    }

    private Button AddSwatch(string name, int? id, string fill, string font)
    {
        bool active = LeadLabelFilter.Selected(_username) == id;
        var swatch = new Button { Text = name, FontSize = 11, HeightRequest = 28,
            BackgroundColor = Color.FromArgb(fill), TextColor = Color.FromArgb(font),
            BorderColor = active ? MustCallVisuals.HighlightBackground : Colors.Transparent,
            BorderWidth = active ? 3 : 0, FontAttributes = active ? FontAttributes.Bold : FontAttributes.None,
            Margin = new Thickness(2), Padding = new Thickness(6, 0) };
        swatch.Clicked += (_, _) =>
        { if (id == null) LeadLabelFilter.Clear(_username);
            else LeadLabelFilter.Select(_username, id);
            Dispatcher.Dispatch(_changed); };
        if (id == null || id == LeadLabelFilter.NoLabel) _swatches.Children.Add(swatch);
        return swatch;
    }
}

public sealed class MustCallControl : ContentView
{
    private readonly Client _client;
    private readonly Func<Task>? _afterChange;
    private readonly Button _button;
    private readonly MustCallBadge _badge;

    public MustCallControl(Client client, Func<Task>? afterChange = null)
    {
        _client = client;
        _afterChange = afterChange;
        _badge = new MustCallBadge(client);
        _button = new Button
        {
            FontSize = 18, WidthRequest = 28, HeightRequest = 28,
            Padding = new Thickness(0), MinimumWidthRequest = 0,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = MustCallVisuals.HighlightBackground
        };
        _button.Clicked += ToggleAsync;
        _badge.Margin = new Thickness(0, 0, 4, 0);
        Content = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
            HorizontalOptions = LayoutOptions.Start,
            Children = { _badge, _button } };
        ApplyText();
    }

    private async void ToggleAsync(object? sender, EventArgs e)
    {
        var db = MauiProgram.AppServices?.GetService(typeof(ClientDatabaseService)) as ClientDatabaseService;
        if (db == null) return;
        _button.IsEnabled = false;
        try
        {
            bool enabled = !_client.IsMustCall;
            if (await db.SetMustCallAsync(_client.Username, [_client.Id], enabled) == 0) return;
            _client.IsMustCall = enabled;
            _client.MustCallSetAt = enabled ? DateTime.UtcNow : null;
            _badge.IsVisible = enabled;
            ApplyText();
            if (_afterChange != null) await _afterChange();
        }
        finally { _button.IsEnabled = true; }
    }

    private void ApplyText()
    {
        _button.Text = _client.IsMustCall
            ? AppStrings.UnmarkMustCallCompact : AppStrings.MarkMustCallCompact;
        SemanticProperties.SetDescription(_button, _client.IsMustCall
            ? AppStrings.UnmarkMustCall : AppStrings.MarkMustCall);
    }
}
