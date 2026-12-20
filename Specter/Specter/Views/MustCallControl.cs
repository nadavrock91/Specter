using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class MustCallBadge : Label
{
    public MustCallBadge(Client client)
    {
        Text = AppStrings.MustCallTitle;
        IsVisible = client.IsMustCall;
        TextColor = Color.FromArgb("#FFD54F");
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
            FontSize = 10, HeightRequest = 28, Padding = new Thickness(6, 0),
            BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White
        };
        _button.Clicked += ToggleAsync;
        Content = new HorizontalStackLayout { Spacing = 8, Children = { _badge, _button } };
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

    private void ApplyText() => _button.Text = _client.IsMustCall
        ? AppStrings.UnmarkMustCall : AppStrings.MarkMustCall;
}
