using Specter.Services;

namespace Specter.Views;

public static class StyleColorHelper
{
    public static void Apply(
        VisualElement card,
        IEnumerable<Label> labels,
        ResolvedStyleColors? style,
        Color defaultFill,
        Color defaultFont)
    {
        Color fill = defaultFill;
        Color font = defaultFont;
        if (style != null)
        {
            fill = Color.FromArgb(style.FillColor);
            font = Color.FromArgb(style.FontColor);
        }

        card.BackgroundColor = fill;
        foreach (var label in labels)
            label.TextColor = font;
    }

    public static void Apply(
        Button button,
        ResolvedStyleColors? style,
        Color defaultFill,
        Color defaultFont)
    {
        Color fill = defaultFill;
        Color font = defaultFont;
        if (style != null)
        {
            fill = Color.FromArgb(style.FillColor);
            font = Color.FromArgb(style.FontColor);
        }

        button.BackgroundColor = fill;
        button.TextColor = font;
    }
}
