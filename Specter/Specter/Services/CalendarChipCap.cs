using Specter.Models;

namespace Specter.Services;

public sealed record CalendarChipSlice<T>(IReadOnlyList<T> Visible, int HiddenCount);

public static class CalendarChipCap
{
    public static CalendarChipSlice<T> Apply<T>(IReadOnlyList<T> items, int limit)
    {
        int visibleCount = Math.Min(items.Count,
            Math.Clamp(limit, CalendarDayChipLimit.Minimum, CalendarDayChipLimit.Maximum));
        return new CalendarChipSlice<T>(items.Take(visibleCount).ToArray(),
            items.Count - visibleCount);
    }
}
