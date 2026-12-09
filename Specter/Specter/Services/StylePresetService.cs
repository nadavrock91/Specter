using Specter.Models;

namespace Specter.Services;

public sealed record ResolvedStyleColors(string FillColor, string FontColor);

public class StylePresetService
{
    private readonly ClientDatabaseService _clientDb;

    public StylePresetService(ClientDatabaseService clientDb)
    {
        _clientDb = clientDb;
    }

    public async Task<List<StylePreset>> GetPresetsAsync(string username)
    {
        var connection = await _clientDb.GetConnectionAsync();
        var presets = await connection.Table<StylePreset>()
            .Where(preset => preset.Username == username)
            .ToListAsync();
        return presets
            .OrderBy(preset => preset.SortOrder)
            .ThenBy(preset => preset.Id)
            .ToList();
    }

    public async Task<StylePreset> AddPresetAsync(
        string username,
        string name,
        string fillColor,
        string fontColor)
    {
        var connection = await _clientDb.GetConnectionAsync();
        var presets = await connection.Table<StylePreset>()
            .Where(preset => preset.Username == username)
            .ToListAsync();
        var preset = new StylePreset
        {
            Username = username,
            Name = name,
            FillColor = fillColor,
            FontColor = fontColor,
            SortOrder = presets.Count == 0 ? 0 : presets.Max(item => item.SortOrder) + 1
        };
        await connection.InsertAsync(preset);
        return preset;
    }

    public async Task UpdatePresetAsync(StylePreset preset, string username)
    {
        var connection = await _clientDb.GetConnectionAsync();
        await connection.ExecuteAsync(
            "UPDATE style_presets SET Name = ?, FillColor = ?, FontColor = ? WHERE Id = ? AND Username = ?",
            preset.Name, preset.FillColor, preset.FontColor, preset.Id, username);
    }

    public async Task<int> GetUsageCountAsync(int presetId, string username)
    {
        var connection = await _clientDb.GetConnectionAsync();
        int itemCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM shift_checklist_items WHERE StylePresetId = ? AND Username = ?",
            presetId, username);
        int sectionCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM shift_checklist_section_styles WHERE StylePresetId = ? AND Username = ?",
            presetId, username);
        return itemCount + sectionCount;
    }

    public async Task DeletePresetAsync(int presetId, string username)
    {
        var connection = await _clientDb.GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            database.Execute(
                "UPDATE shift_checklist_items SET StylePresetId = NULL, CustomFillColor = NULL, CustomFontColor = NULL WHERE StylePresetId = ? AND Username = ?",
                presetId, username);
            database.Execute(
                "UPDATE shift_checklist_section_styles SET StylePresetId = NULL, CustomFillColor = NULL, CustomFontColor = NULL WHERE StylePresetId = ? AND Username = ?",
                presetId, username);
            database.Execute(
                "DELETE FROM style_presets WHERE Id = ? AND Username = ?",
                presetId, username);
        });
    }

    public async Task MovePresetAsync(int presetId, string username, int direction)
    {
        var connection = await _clientDb.GetConnectionAsync();
        var presets = await GetPresetsAsync(username);
        int index = presets.FindIndex(preset => preset.Id == presetId);
        int targetIndex = index + direction;
        if (index < 0 || targetIndex < 0 || targetIndex >= presets.Count)
            return;

        var preset = presets[index];
        var target = presets[targetIndex];
        int currentOrder = preset.SortOrder;
        preset.SortOrder = target.SortOrder;
        target.SortOrder = currentOrder;
        if (preset.SortOrder == target.SortOrder)
        {
            preset.SortOrder = targetIndex;
            target.SortOrder = index;
        }

        await connection.RunInTransactionAsync(database =>
        {
            database.Update(preset);
            database.Update(target);
        });
    }

    public ResolvedStyleColors? Resolve(
        int? presetId,
        string? customFillColor,
        string? customFontColor,
        IEnumerable<StylePreset> presets)
    {
        if (presetId.HasValue)
        {
            var preset = presets.FirstOrDefault(candidate => candidate.Id == presetId.Value);
            if (preset != null &&
                TryNormalizeHex(preset.FillColor, out string presetFill) &&
                TryNormalizeHex(preset.FontColor, out string presetFont))
            {
                return new ResolvedStyleColors(presetFill, presetFont);
            }
            return null;
        }

        if (TryNormalizeHex(customFillColor, out string customFill) &&
            TryNormalizeHex(customFontColor, out string customFont))
        {
            return new ResolvedStyleColors(customFill, customFont);
        }

        return null;
    }

    public static bool TryNormalizeHex(string? value, out string normalized)
    {
        normalized = "";
        string candidate = (value ?? "").Trim();
        if (!candidate.StartsWith('#'))
            candidate = $"#{candidate}";

        string digits = candidate[1..];
        if (digits.Length is not (3 or 4 or 6 or 8) ||
            digits.Any(character => !Uri.IsHexDigit(character)))
        {
            return false;
        }

        try
        {
            _ = Color.FromArgb(candidate);
            normalized = candidate.ToUpperInvariant();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
