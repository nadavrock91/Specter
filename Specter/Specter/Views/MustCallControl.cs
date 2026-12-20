using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class MustCallVisuals
{
    public static Color HighlightBackground { get; } = Color.FromArgb("#FFD54F");
    public static Color HighlightForeground { get; } = Color.FromArgb("#212121");
}

public sealed class MustCallBadge : Label
{
    public MustCallBadge(Client client)
    {
        Text = AppStrings.MustCallTitle;
        IsVisible = client.IsMustCall;
        TextColor = MustCallVisuals.HighlightBackground;
        FontAttributes = FontAttributes.Bold;
        FontSize = 12;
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
