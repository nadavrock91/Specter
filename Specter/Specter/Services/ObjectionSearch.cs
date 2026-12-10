namespace Specter.Services;

public static class ObjectionSearch
{
    public static bool Matches(string? value, string? query) =>
        string.IsNullOrWhiteSpace(query) ||
        (value ?? "").Contains(query.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool MatchesAny(string? query, params string?[] values) =>
        string.IsNullOrWhiteSpace(query) || values.Any(value => Matches(value, query));
}
