namespace Specter.Services;

public static class LoginControlStyles
{
    public static void ConfigureCursor()
    {
#if WINDOWS
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("VisibleLoginCursor", (handler, _) =>
        {
            handler.PlatformView.SelectionHighlightColor =
                new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.White);
        });
        Microsoft.Maui.Handlers.CheckBoxHandler.Mapper.AppendToMapping("VisibleCheckMark", (handler, _) =>
        {
            var border = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 87, 166, 255));
            var fill = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 87, 166, 255));
            var tick = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 17, 24, 39));
            var resources = handler.PlatformView.Resources;
            resources["CheckBoxCheckBackgroundStrokeUnchecked"] = border;
            resources["CheckBoxCheckBackgroundStrokeUncheckedPointerOver"] = border;
            resources["CheckBoxCheckBackgroundFillChecked"] = fill;
            resources["CheckBoxCheckBackgroundFillCheckedPointerOver"] = fill;
            resources["CheckBoxCheckGlyphForegroundChecked"] = tick;
            resources["CheckBoxCheckGlyphForegroundCheckedPointerOver"] = tick;
        });
#endif
    }

    public static void ApplyTo(ResourceDictionary resources)
    {
        resources.Add(new Style(typeof(Entry))
        {
            Setters =
            {
                new Setter { Property = Entry.BackgroundColorProperty, Value = Color.FromArgb("#303044") },
                new Setter { Property = Entry.TextColorProperty, Value = Colors.White },
                new Setter { Property = Entry.PlaceholderColorProperty, Value = Color.FromArgb("#BFC2D4") }
            }
        });

        resources.Add(new Style(typeof(CheckBox))
        {
            Setters =
            {
                new Setter { Property = CheckBox.ColorProperty, Value = Color.FromArgb("#57A6FF") },
                new Setter { Property = CheckBox.BackgroundColorProperty, Value = Color.FromArgb("#303044") }
            }
        });
    }
}
