using Specter.Models;

namespace Specter.Services;

public static class SaleSearch
{
    public static bool Matches(SaleRecord record, string query,
        IReadOnlyDictionary<int, string> typeNames,
        IReadOnlyDictionary<int, string> conductNames,
        IReadOnlyDictionary<int, Client> linkedLeads)
    {
        query = query.Trim();
        if (query.Length == 0) return true;

        var sale = record.Sale;
        if (Contains(sale.Name, query) || Contains(sale.ClientNumber, query) ||
            PhoneMatches(sale.ClientNumber, query) ||
            record.TypeIds.Any(id => typeNames.TryGetValue(id, out var name) &&
                Contains(name, query)) ||
            record.ConductIds.Any(id => conductNames.TryGetValue(id, out var name) &&
                Contains(name, query))) return true;

        if (!sale.ArchivedClientId.HasValue ||
            !linkedLeads.TryGetValue(sale.ArchivedClientId.Value, out var lead))
            return false;

        return Contains(lead.Title, query) || Contains(lead.Notes, query) ||
            PhoneMatches(lead.PhoneNumber, query);
    }

    private static bool Contains(string? value, string query) =>
        value?.Contains(query, StringComparison.OrdinalIgnoreCase) == true;

    private static bool PhoneMatches(string? phone, string query)
    {
        if (string.IsNullOrWhiteSpace(phone) ||
            !query.All(character => char.IsAsciiDigit(character) ||
                char.IsWhiteSpace(character) || character is '-' or '+') ||
            !query.Any(char.IsAsciiDigit)) return false;

        string normalizedPhone = NormalizePhone(phone);
        string normalizedQuery = NormalizePhone(query);
        return normalizedQuery.Length > 0 &&
            normalizedPhone.Contains(normalizedQuery, StringComparison.Ordinal);
    }

    private static string NormalizePhone(string value)
    {
        string trimmed = value.TrimStart();
        string digits = new(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (trimmed.StartsWith("+972", StringComparison.Ordinal) &&
            digits.StartsWith("972", StringComparison.Ordinal))
            return digits[3..];
        return digits.StartsWith('0') ? digits[1..] : digits;
    }
}
