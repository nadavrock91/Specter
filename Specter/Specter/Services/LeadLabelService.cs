using Specter.Models;

namespace Specter.Services;

public sealed class LeadLabelService
{
    private readonly ClientDatabaseService _db;
    private static IReadOnlyDictionary<int, LeadColorLabel> _cache = new Dictionary<int, LeadColorLabel>();

    public LeadLabelService(ClientDatabaseService db) => _db = db;

    public static LeadColorLabel? Resolve(int? id) => id.HasValue && _cache.TryGetValue(id.Value, out var label)
        ? label : null;

    internal static void SetCache(IEnumerable<LeadColorLabel> labels) =>
        _cache = labels.ToDictionary(label => label.Id);

    public async Task<List<LeadColorLabel>> GetAsync(string username)
    {
        var conn = await _db.GetConnectionAsync();
        return (await conn.Table<LeadColorLabel>().Where(label => label.Username == username).ToListAsync())
            .OrderBy(label => label.SortOrder).ThenBy(label => label.Id).ToList();
    }

    private async Task RefreshCacheAsync()
    {
        var conn = await _db.GetConnectionAsync();
        SetCache(await conn.Table<LeadColorLabel>().ToListAsync());
    }

    public async Task SaveAsync(LeadColorLabel label)
    {
        var conn = await _db.GetConnectionAsync();
        if (label.Id == 0)
        {
            var existing = await GetAsync(label.Username);
            label.SortOrder = existing.Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1;
            await conn.InsertAsync(label);
        }
        else await conn.ExecuteAsync(
            "UPDATE lead_color_labels SET Name = ?, FillColor = ?, FontColor = ?, Meaning = ? WHERE Id = ? AND Username = ?",
            label.Name, label.FillColor, label.FontColor, label.Meaning, label.Id, label.Username);
        await RefreshCacheAsync();
    }

    public async Task MoveAsync(LeadColorLabel label, int direction)
    {
        var labels = await GetAsync(label.Username);
        int index = labels.FindIndex(x => x.Id == label.Id);
        int target = index + direction;
        if (index < 0 || target < 0 || target >= labels.Count) return;
        labels.RemoveAt(index);
        labels.Insert(target, label);
        var conn = await _db.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            for (int i = 0; i < labels.Count; i++)
                db.Execute("UPDATE lead_color_labels SET SortOrder = ? WHERE Id = ? AND Username = ?",
                    i, labels[i].Id, label.Username);
        });
        await RefreshCacheAsync();
    }

    public async Task<int> CountUsageAsync(LeadColorLabel label)
    {
        var conn = await _db.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM clients WHERE Username = ? AND LabelId = ?", label.Username, label.Id);
    }

    public async Task DeleteAsync(LeadColorLabel label)
    {
        var conn = await _db.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            db.Execute("UPDATE clients SET LabelId = NULL WHERE Username = ? AND LabelId = ?",
                label.Username, label.Id);
            db.Execute("DELETE FROM lead_color_labels WHERE Id = ? AND Username = ?", label.Id, label.Username);
        });
        await RefreshCacheAsync();
    }

    public async Task SetForLeadsAsync(string username, IEnumerable<int> ids, int? labelId)
    {
        var conn = await _db.GetConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            if (labelId.HasValue && db.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM lead_color_labels WHERE Id = ? AND Username = ?", labelId.Value, username) != 1)
                throw new InvalidOperationException(AppStrings.LabelNotFound);
            foreach (int id in ids.Distinct())
            {
                int changed = db.Execute(
                    "UPDATE clients SET LabelId = ?, UpdatedAt = ? WHERE Id = ? AND Username = ?",
                    labelId, DateTime.UtcNow, id, username);
                if (changed != 1) throw new InvalidOperationException(AppStrings.LabelLeadMissing);
            }
        });
    }
}
