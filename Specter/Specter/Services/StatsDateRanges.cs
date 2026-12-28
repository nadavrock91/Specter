using Specter.Models;

namespace Specter.Services;

public enum StatsRangePreset
{
    AllTime,
    ThisMonth,
    LastMonth,
    Last30Days,
    Last90Days,
    ThisYear,
    Custom
}

public sealed record StatsDateRange(DateTime? Start, DateTime? End)
{
    public bool Contains(Client client)
    {
        if (!Start.HasValue) return true; // Preserve the existing all-time view.
        return client.ArchivedAt.HasValue && client.ArchivedAt.Value.Date >= Start.Value.Date &&
            client.ArchivedAt.Value.Date <= End!.Value.Date;
    }

    public List<Client> Filter(IEnumerable<Client> clients) => clients.Where(Contains).ToList();
}

public sealed record StatsRangeSelection(StatsDateRange Current, StatsDateRange? Previous);

public static class StatsDateRanges
{
    public static IReadOnlyDictionary<int, int> ConductCountsForMonth(DateTime month,
        IEnumerable<Client> archivedLeads, IEnumerable<SaleRecord> sales)
    {
        var leadIds = archivedLeads.Select(client => client.Id).ToHashSet();
        return sales.Where(record => record.Sale.ArchivedClientId is int leadId &&
                leadIds.Contains(leadId) && record.Sale.Date.Year == month.Year &&
                record.Sale.Date.Month == month.Month)
            .SelectMany(record => record.ConductIds)
            .GroupBy(id => id)
            .ToDictionary(group => group.Key, group => group.Count());
    }

    public static StatsRangeSelection Select(StatsRangePreset preset, DateTime today,
        DateTime? customStart = null, DateTime? customEnd = null)
    {
        today = today.Date;
        if (preset == StatsRangePreset.AllTime)
            return new(new StatsDateRange(null, null), null);

        DateTime start, end;
        switch (preset)
        {
            case StatsRangePreset.ThisMonth:
                start = new DateTime(today.Year, today.Month, 1);
                end = today;
                DateTime previousStart = start.AddMonths(-1);
                DateTime previousEnd = previousStart.AddDays(Math.Min(today.Day,
                    DateTime.DaysInMonth(previousStart.Year, previousStart.Month)) - 1);
                return new(new StatsDateRange(start, end),
                    new StatsDateRange(previousStart, previousEnd));
            case StatsRangePreset.LastMonth:
                end = new DateTime(today.Year, today.Month, 1).AddDays(-1);
                start = new DateTime(end.Year, end.Month, 1);
                break;
            case StatsRangePreset.Last30Days:
                start = today.AddDays(-29);
                end = today;
                break;
            case StatsRangePreset.Last90Days:
                start = today.AddDays(-89);
                end = today;
                break;
            case StatsRangePreset.ThisYear:
                start = new DateTime(today.Year, 1, 1);
                end = today;
                break;
            default:
                start = (customStart ?? today).Date;
                end = (customEnd ?? today).Date;
                break;
        }
        var current = new StatsDateRange(start, end);
        if (end < start) return new(current, null);
        int days = (end - start).Days + 1;
        return new(current, new StatsDateRange(start.AddDays(-days), start.AddDays(-1)));
    }
}
