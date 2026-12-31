namespace Specter.Services;

public sealed record SaleEntryDraft(string Username, string Name, string ClientNumber,
    DateTime Date, IReadOnlyCollection<int> TypeIds, IReadOnlyCollection<int> ConductIds,
    bool Connected = false, DateTime? ConnectedDate = null,
    bool LimitToSelectedMonth = true, DateTime? FollowUpDate = null);

public sealed record BatchSaleSaveResult(IReadOnlyList<SaleEntryError> Errors,
    IReadOnlyList<int> SaleIds);

public enum SaleEntryError
{
    None,
    NameRequired,
    ClientNumberRequired,
    TypeRequired,
    OutsideSelectedMonth
}

public static class SaleEntryValidation
{
    public static SaleEntryError Check(SaleEntryDraft entry, DateTime? selectedMonth = null,
        bool requireType = true)
    {
        if (string.IsNullOrWhiteSpace(entry.Name)) return SaleEntryError.NameRequired;
        if (string.IsNullOrWhiteSpace(entry.ClientNumber)) return SaleEntryError.ClientNumberRequired;
        if (requireType && entry.TypeIds.Count == 0) return SaleEntryError.TypeRequired;
        if (entry.LimitToSelectedMonth && selectedMonth.HasValue &&
            (entry.Date.Year != selectedMonth.Value.Year ||
            entry.Date.Month != selectedMonth.Value.Month))
            return SaleEntryError.OutsideSelectedMonth;
        return SaleEntryError.None;
    }
}
