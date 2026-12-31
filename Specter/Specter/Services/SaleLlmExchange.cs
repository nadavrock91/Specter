using System.Globalization;
using System.Text.Json;
using Specter.Models;

namespace Specter.Services;

public enum SaleImportIssueKind
{
    MissingDate,
    InvalidDate,
    UnknownSaleType,
    UnknownConduct,
    ConnectedDateDefaulted,
    InvalidFollowUpDate
}

public sealed record SaleImportIssue(SaleImportIssueKind Kind, string Value = "");

public sealed record SaleImportRow(string Name, string ClientNumber, DateTime? Date,
    IReadOnlyList<int> TypeIds, IReadOnlyList<int> ConductIds, bool Connected,
    DateTime? ConnectedDate, IReadOnlyList<SaleImportIssue> Issues,
    DateTime? FollowUpDate = null);

public sealed record SaleImportPromptText(string Instruction, string Format,
    string AllowedTypes, string AllowedConducts, string Example, string ExampleName,
    string ExampleNumber, string NotesMarker);

public static class SaleLlmExchange
{
    private const string DateFormat = "yyyy-MM-dd";

    public static string BuildPrompt(IReadOnlyList<SaleType> types,
        IReadOnlyList<SaleConduct> conducts, DateTime exampleDate,
        SaleImportPromptText text)
    {
        var format = new[] { new { name = "", client_number = "", date = DateFormat,
            sale_types = Array.Empty<string>(), conducts = Array.Empty<string>(),
            connected = false, connected_date = "", follow_up_date = "" } };
        var example = new[] { new { name = text.ExampleName,
            client_number = text.ExampleNumber,
            date = exampleDate.Date.ToString(DateFormat, CultureInfo.InvariantCulture),
            sale_types = types.Take(1).Select(type => type.Name).ToArray(),
            conducts = conducts.Take(1).Select(conduct => conduct.Name).ToArray(),
            connected = false, connected_date = "", follow_up_date = "" } };
        var options = new JsonSerializerOptions { WriteIndented = true };
        return string.Join(Environment.NewLine + Environment.NewLine,
            text.Instruction,
            text.Format + Environment.NewLine +
                JsonSerializer.Serialize(format, options),
            text.AllowedTypes + Environment.NewLine +
                JsonSerializer.Serialize(types.Select(type => type.Name).ToArray(), options),
            text.AllowedConducts + Environment.NewLine +
                JsonSerializer.Serialize(conducts.Select(conduct => conduct.Name).ToArray(), options),
            text.Example + Environment.NewLine +
                JsonSerializer.Serialize(example, options),
            text.NotesMarker + Environment.NewLine);
    }

    public static bool TryParse(string text, IReadOnlyList<SaleType> types,
        IReadOnlyList<SaleConduct> conducts, out IReadOnlyList<SaleImportRow> rows)
    {
        rows = [];
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Array) return false;
            var typeNames = types.GroupBy(type => type.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First().Id,
                    StringComparer.OrdinalIgnoreCase);
            var conductNames = conducts.GroupBy(conduct => conduct.Name.Trim(),
                StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key,
                    group => group.First().Id, StringComparer.OrdinalIgnoreCase);
            var parsed = new List<SaleImportRow>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) return false;
                string name = ReadString(item, "name");
                string clientNumber = ReadString(item, "client_number");
                string dateText = ReadString(item, "date").Trim();
                DateTime? date = ParseDate(dateText);
                var issues = new List<SaleImportIssue>();
                if (date == null)
                    issues.Add(new(dateText.Length == 0 ? SaleImportIssueKind.MissingDate :
                        SaleImportIssueKind.InvalidDate, dateText));
                var typeIds = MatchNames(ReadNames(item, "sale_types"), typeNames,
                    SaleImportIssueKind.UnknownSaleType, issues);
                var conductIds = MatchNames(ReadNames(item, "conducts"), conductNames,
                    SaleImportIssueKind.UnknownConduct, issues);
                bool connected = ReadConnected(item);
                DateTime? connectedDate = null;
                if (connected)
                {
                    string connectedText = ReadString(item, "connected_date").Trim();
                    connectedDate = ParseDate(connectedText);
                    if (connectedDate == null)
                    {
                        connectedDate = date;
                        issues.Add(new(SaleImportIssueKind.ConnectedDateDefaulted,
                            connectedText));
                    }
                }
                string followUpText = ReadString(item, "follow_up_date").Trim();
                DateTime? followUpDate = followUpText.Length == 0 ? null :
                    ParseFollowUpDate(followUpText);
                if (!connected && followUpText.Length > 0 && followUpDate == null)
                    issues.Add(new(SaleImportIssueKind.InvalidFollowUpDate, followUpText));
                parsed.Add(new(name, clientNumber, date, typeIds, conductIds,
                    connected, connectedDate, issues,
                    connected ? null : followUpDate));
            }
            rows = parsed;
            return true;
        }
        catch (JsonException) { return false; }
        catch (InvalidOperationException) { return false; }
    }

    private static string ReadString(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var value) || value.ValueKind == JsonValueKind.Null)
            return "";
        if (value.ValueKind != JsonValueKind.String) throw new JsonException();
        return value.GetString() ?? "";
    }

    private static bool ReadConnected(JsonElement item)
    {
        if (!item.TryGetProperty("connected", out var value) ||
            value.ValueKind is JsonValueKind.Null or JsonValueKind.False) return false;
        if (value.ValueKind == JsonValueKind.True) return true;
        if (value.ValueKind == JsonValueKind.String && value.GetString() == "") return false;
        throw new JsonException();
    }

    private static IReadOnlyList<string> ReadNames(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var value) || value.ValueKind == JsonValueKind.Null)
            return [];
        if (value.ValueKind != JsonValueKind.Array) throw new JsonException();
        var names = new List<string>();
        foreach (var name in value.EnumerateArray())
        {
            if (name.ValueKind != JsonValueKind.String) throw new JsonException();
            names.Add((name.GetString() ?? "").Trim());
        }
        return names;
    }

    private static IReadOnlyList<int> MatchNames(IReadOnlyList<string> names,
        IReadOnlyDictionary<string, int> known, SaleImportIssueKind unknownKind,
        List<SaleImportIssue> issues)
    {
        var ids = new List<int>();
        foreach (string name in names.Where(name => name.Length > 0))
        {
            if (known.TryGetValue(name, out int id)) ids.Add(id);
            else issues.Add(new(unknownKind, name));
        }
        return ids.Distinct().ToArray();
    }

    private static DateTime? ParseDate(string text) =>
        DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? date.Date : null;

    private static DateTime? ParseFollowUpDate(string text) =>
        DateTime.TryParseExact(text, [DateFormat, "yyyy-MM-dd HH:mm"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
