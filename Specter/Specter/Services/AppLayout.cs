using System.Diagnostics;

namespace Specter.Services;

public static class AppLayout
{
    private const char LeftToRightIsolate = '\u2066';
    private const char PopDirectionalIsolate = '\u2069';

    public static bool IsRightToLeft => AppStrings.Language == AppLanguage.Hebrew;

    public static FlowDirection CurrentFlowDirection => IsRightToLeft
        ? FlowDirection.RightToLeft
        : FlowDirection.LeftToRight;

    public static string PreviousSymbol => IsRightToLeft ? "›" : "‹";
    public static string NextSymbol => IsRightToLeft ? "‹" : "›";

    public static void ApplyDirection(VisualElement element) =>
        element.FlowDirection = CurrentFlowDirection;

    public static T KeepLeftToRight<T>(T element) where T : VisualElement
    {
        element.FlowDirection = FlowDirection.LeftToRight;
        return element;
    }

    public static string FixedText(object? value) =>
        $"{LeftToRightIsolate}{value}{PopDirectionalIsolate}";

    public static void ScrollToFlowStart(ScrollView scrollView, VisualElement content)
    {
        scrollView.Dispatcher.Dispatch(async () =>
        {
            try
            {
                double horizontalOffset = IsRightToLeft
                    ? Math.Max(0, content.Width - scrollView.Width)
                    : 0;
                await scrollView.ScrollToAsync(
                    horizontalOffset,
                    scrollView.ScrollY,
                    animated: false);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to scroll to the flow-direction start: {ex}");
            }
        });
    }
}
