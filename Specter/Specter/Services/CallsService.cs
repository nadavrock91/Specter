using System.Globalization;
using Specter.Models;

namespace Specter.Services;

public sealed record CallCategorySummary(int CategoryKey, string Name, int Calls,
    int Sold, int NotSold)
{
    public double? ClosingPercentage => Sold + NotSold == 0
        ? null : 100d * Sold / (Sold + NotSold);
}

public sealed class CallsSnapshot
{
    private readonly List<StatOccurrence> _calls;
    private readonly List<Client> _archived;
    private readonly Dictionary<int, Client> _clients;
    private readonly Dictionary<int, string> _categoryNames;

    public CallsSnapshot(List<StatOccurrence> calls, List<Client> clients,
        List<ClientCategory> categories)
    {
        _calls = calls;
        _archived = clients.Where(client => client.IsArchived).ToList();
        _clients = clients.ToDictionary(client => client.Id);
        _categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);
        foreach (var call in calls.Where(call => call.CallCategoryId > 0 &&
            !string.IsNullOrWhiteSpace(call.CallCategoryName)))
            _categoryNames.TryAdd(call.CallCategoryId!.Value, call.CallCategoryName!);
    }

    public int DayCount(DateTime day) => _calls.Count(call => call.LocalDate == DateCode(day));

    public List<CallCategorySummary> DayCategories(DateTime day) =>
        Summarize(_calls.Where(call => call.LocalDate == DateCode(day)), []);

    public List<CallCategorySummary> PeriodCategories(DateTime? start, DateTime? end)
    {
        string? first = start.HasValue ? DateCode(start.Value) : null;
        string? last = end.HasValue ? DateCode(end.Value) : null;
        var calls = _calls.Where(call => (first == null || string.CompareOrdinal(call.LocalDate, first) >= 0) &&
            (last == null || string.CompareOrdinal(call.LocalDate, last) < 0));
        var archived = _archived.Where(client =>
        {
            if (!client.ArchivedAt.HasValue) return false;
            string date = PointsService.LocalDateCode(client.ArchivedAt.Value);
            return (first == null || string.CompareOrdinal(date, first) >= 0) &&
                (last == null || string.CompareOrdinal(date, last) < 0);
        });
        return Summarize(calls, archived);
    }

    private List<CallCategorySummary> Summarize(IEnumerable<StatOccurrence> calls,
        IEnumerable<Client> archived)
    {
        var callCounts = calls.GroupBy(CategoryKey).ToDictionary(group => group.Key, group => group.Count());
        var outcomes = archived.Select(client => (Key: ArchiveCategoryKey(client),
            Outcome: AppStrings.NormalizeArchiveOutcome(client.ArchiveOutcome)))
            .Where(item => item.Outcome is ArchiveOutcomeValues.Sold or ArchiveOutcomeValues.NotSold)
            .GroupBy(item => item.Key)
            .ToDictionary(group => group.Key, group => (
                Sold: group.Count(item => item.Outcome == ArchiveOutcomeValues.Sold),
                NotSold: group.Count(item => item.Outcome == ArchiveOutcomeValues.NotSold)));
        return callCounts.Keys.Union(outcomes.Keys).Select(key => new CallCategorySummary(
            key, Name(key), callCounts.GetValueOrDefault(key),
            outcomes.GetValueOrDefault(key).Sold, outcomes.GetValueOrDefault(key).NotSold))
            .OrderByDescending(item => item.Calls).ThenByDescending(item => item.Sold)
            .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private int CategoryKey(StatOccurrence call)
    {
        if (!call.ClientId.HasValue) return -1;
        int key = call.CallCategoryId ?? (_clients.GetValueOrDefault(call.ClientId.Value)?.CategoryId ?? 0);
        return key > 0 && !_categoryNames.ContainsKey(key) ? 0 : key;
    }

    private int ArchiveCategoryKey(Client client) => client.CategoryId is int id &&
        _categoryNames.ContainsKey(id) ? id : 0;

    private string Name(int key) => key switch
    {
        -1 => AppStrings.CallsUnassigned,
        0 => AppStrings.NoCategory,
        _ => _categoryNames.GetValueOrDefault(key, AppStrings.NoCategory)
    };

    private static string DateCode(DateTime date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed class CallsService(ClientDatabaseService database)
{
    public async Task<CallsSnapshot> GetAsync(string username)
    {
        var conn = await database.GetConnectionAsync();
        var calls = await conn.Table<StatOccurrence>().Where(item =>
            item.Username == username && item.StatCode == RewardStatCodes.CallAttempt).ToListAsync();
        var clients = await conn.Table<Client>().Where(item => item.Username == username).ToListAsync();
        var categories = await conn.Table<ClientCategory>().Where(item => item.Username == username).ToListAsync();
        return new CallsSnapshot(calls, clients, categories);
    }
}
