using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Specter.Models;
using SQLite;

namespace Specter.Services;

public sealed record SalesGameAdd(int Index, string Text, int Priority, string Category);
public sealed record SalesGamePriorityChange(int PointId, int Priority);
public sealed record SalesGameTextChange(int PointId, string Text);

public sealed class SalesGameExtraction
{
    public List<SalesGameAdd> Adds { get; } = [];
    public List<SalesGamePriorityChange> Priorities { get; } = [];
    public List<SalesGameTextChange> Archives { get; } = [];
    public List<SalesGameTextChange> Updates { get; } = [];
    public List<Func<string>> Warnings { get; } = [];
    public List<string> SkippedLines { get; } = [];
}

public sealed record SalesGameLeadSuggestion(int LeadId, int Score, string Reason);
public sealed record SalesGameFocusSuggestion(string Title, string Reason);
public sealed record SalesGameRecommendations(string ExportId,
    IReadOnlyList<SalesGameLeadSuggestion> LeadPriorities,
    IReadOnlyList<SalesGameFocusSuggestion> Focus,
    string SetupCommands, SetupCommandPreview? SetupPreview);

public sealed class SalesGameService(ClientDatabaseService database, string username)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private Task<ISQLiteAsyncConnection> ConnectionAsync() => database.GetConnectionAsync();

    public async Task<List<SalesGamePoint>> GetPointsAsync(bool archived = false) =>
        (await (await ConnectionAsync()).Table<SalesGamePoint>()
            .Where(x => x.Username == username).ToListAsync())
        .Where(x => archived || !x.IsArchived)
        .OrderByDescending(x => x.Priority).ThenByDescending(x => x.CreatedAt).ToList();

    public async Task<List<SalesGameInterview>> GetInterviewsAsync() =>
        (await (await ConnectionAsync()).Table<SalesGameInterview>()
            .Where(x => x.Username == username).ToListAsync())
        .OrderByDescending(x => x.StartedAt).ToList();

    public async Task<SalesGameInterview> StartInterviewAsync(int count, string focus)
    {
        if (count is < 1 or > 50) throw new ArgumentOutOfRangeException(nameof(count));
        var item = new SalesGameInterview { Username = username, QuestionCount = count, Focus = focus.Trim() };
        await (await ConnectionAsync()).InsertAsync(item);
        return item;
    }

    public async Task SaveTranscriptAsync(SalesGameInterview interview, string transcript)
    {
        interview.Transcript = transcript.Trim();
        await (await ConnectionAsync()).UpdateAsync(interview);
    }

    public async Task DeleteInterviewAsync(SalesGameInterview interview, bool deletePoints)
    {
        var conn = await ConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            var points = db.Table<SalesGamePoint>().Where(x => x.Username == username && x.InterviewId == interview.Id).ToList();
            foreach (var point in points)
            {
                if (deletePoints) db.Delete(point);
                else { point.InterviewId = null; db.Update(point); }
            }
            db.Execute("DELETE FROM sales_game_interviews WHERE Id = ? AND Username = ?", interview.Id, username);
        });
    }

    public static string InterviewPrompt(int count, string focus, IReadOnlyList<SalesGamePoint> points)
    {
        var text = new StringBuilder();
        text.AppendLine("You are interviewing me about my phone sales game.");
        text.AppendLine("Cover products and sale types, target customers, targets, a typical shift and call sequence, what works, what fails, recurring objections, follow-up habits, constraints, and near-term goals.");
        if (!string.IsNullOrWhiteSpace(focus)) text.AppendLine("Optional focus: " + focus.Trim());
        text.AppendLine($"This interview has exactly {count} questions. Follow-up and clarifying questions count toward the {count}.");
        text.AppendLine($"Before asking anything, write your plan: a numbered list of {count} short question topics (topics only, not full questions), chosen to cover what you don't already know about me. You may adjust later topics based on my answers, but the total stays {count}.");
        text.AppendLine($"Then ask one question at a time. Start every question with \"Question X of {count} ({{R}} remaining)\".");
        text.AppendLine("Go deeper on important answers, do not repeat what you already know, and stay in character.");
        text.AppendLine($"After I answer Question {count}, do not ask anything else. End with a short summary of what you learned and the line \"Interview complete.\"");
        text.AppendLine("If I say \"stop\" at any point, end the same way immediately.");
        text.AppendLine("WHAT I HAVE ALREADY SAID ABOUT MY SALES GAME:");
        if (points.Count == 0) text.AppendLine("- Nothing yet.");
        foreach (var point in points) text.AppendLine($"- (Priority {point.Priority}) {point.Text}");
        text.AppendLine("Begin the interview now with your first question.");
        return text.ToString();
    }

    public static string ExtractionPrompt(SalesGameInterview interview, IReadOnlyList<SalesGamePoint> points)
    {
        var text = new StringBuilder();
        text.AppendLine("Extract durable knowledge about my phone sales game from the interview transcript.");
        text.AppendLine("Extract only useful facts, preferences, motivations, constraints, patterns, goals, or corrections. Avoid duplicates and temporary conversational details.");
        text.AppendLine("When the conversation corrects, updates, or deepens an existing data point, propose updatePoint for its ID instead of adding a duplicate. Leave existing points unchanged when there is no clear new information.");
        text.AppendLine("Write every addPoint and updatePoint in the first person, as I would say it about myself. Never use he, she, the user, or my name in a point. Keep each point a single, self-contained statement.");
        text.AppendLine("CURRENT DATA POINTS:");
        if (points.Count == 0) text.AppendLine("- None.");
        foreach (var point in points) text.AppendLine($"[ID:{point.Id}] [Priority:{point.Priority}] [Category:{(string.IsNullOrEmpty(point.Category) ? "No category" : point.Category)}] {point.Text}");
        text.AppendLine("INTERVIEW TRANSCRIPT:");
        text.AppendLine(interview.Transcript);
        text.AppendLine("Return ONLY applicable lines in exactly these formats:");
        text.AppendLine("addPoint[1] = \"text\"; addPriority[1] = 4;");
        text.AppendLine("addCategory[1] = \"free-text category\";");
        text.AppendLine("setPriority[<existing id>] = 2;");
        text.AppendLine("archivePoint[<existing id>] = \"reason\";");
        text.AppendLine("updatePoint[<existing id>] = \"corrected text\";");
        text.AppendLine("addCategory is optional and uses the same index as addPoint. Use priorities 1-5, where 5 is most important. Number added points consecutively from 1. Do not include explanations or Markdown.");
        return text.ToString();
    }

    private static string Decode(string text) => text.Replace("\\\"", "\"").Replace("\\\\", "\\").Trim();

    public static SalesGameExtraction ParseExtraction(string response)
    {
        var result = new SalesGameExtraction();
        string normalized = response.ReplaceLineEndings("\n").Replace("\"\"", "\"");
        var spans = new List<(int Start, int Length)>();
        const string quoted = "\\s*=\\s*\"((?:\\\\.|[^\"\\\\])*)\"\\s*;";
        var add = new Regex("addPoint\\[(\\d+)\\]" + quoted, RegexOptions.IgnoreCase);
        var addPriority = new Regex("addPriority\\[(\\d+)\\]\\s*=\\s*([1-5])\\s*;", RegexOptions.IgnoreCase);
        var addCategory = new Regex("addCategory\\[(\\d+)\\]" + quoted, RegexOptions.IgnoreCase);
        var setPriority = new Regex("setPriority\\[(\\d+)\\]\\s*=\\s*([1-5])\\s*;", RegexOptions.IgnoreCase);
        var archive = new Regex("archivePoint\\[(\\d+)\\]" + quoted, RegexOptions.IgnoreCase);
        var update = new Regex("updatePoint\\[(\\d+)\\]" + quoted, RegexOptions.IgnoreCase);
        var added = new Dictionary<int, string>();
        var priorities = new Dictionary<int, int>();
        var categories = new Dictionary<int, string>();
        void CollectText(Regex regex, Dictionary<int, string> values, string name)
        {
            foreach (Match match in regex.Matches(normalized))
            {
                spans.Add((match.Index, match.Length));
                int index = int.Parse(match.Groups[1].Value);
                if (!values.TryAdd(index, Decode(match.Groups[2].Value)))
                    result.Warnings.Add(() => AppStrings.SalesGameDuplicate(name, index));
            }
        }
        CollectText(add, added, "addPoint");
        CollectText(addCategory, categories, "addCategory");
        foreach (Match match in addPriority.Matches(normalized))
        {
            spans.Add((match.Index, match.Length));
            int index = int.Parse(match.Groups[1].Value);
            if (!priorities.TryAdd(index, int.Parse(match.Groups[2].Value)))
                result.Warnings.Add(() => AppStrings.SalesGameDuplicate("addPriority", index));
        }
        foreach (var (index, value) in added)
        {
            if (!priorities.TryGetValue(index, out int priority))
            {
                priority = 3;
                result.Warnings.Add(() => AppStrings.SalesGameMissingPriority(index));
            }
            result.Adds.Add(new(index, value, priority, categories.GetValueOrDefault(index) ?? ""));
        }
        foreach (int index in priorities.Keys.Where(x => !added.ContainsKey(x)))
            result.Warnings.Add(() => AppStrings.SalesGameUnmatched("addPriority", index));
        foreach (int index in categories.Keys.Where(x => !added.ContainsKey(x)))
            result.Warnings.Add(() => AppStrings.SalesGameUnmatched("addCategory", index));
        foreach (Match match in setPriority.Matches(normalized))
        { spans.Add((match.Index, match.Length)); result.Priorities.Add(new(int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value))); }
        foreach (Match match in archive.Matches(normalized))
        { spans.Add((match.Index, match.Length)); result.Archives.Add(new(int.Parse(match.Groups[1].Value), Decode(match.Groups[2].Value))); }
        foreach (Match match in update.Matches(normalized))
        { spans.Add((match.Index, match.Length)); result.Updates.Add(new(int.Parse(match.Groups[1].Value), Decode(match.Groups[2].Value))); }
        var chars = normalized.ToCharArray();
        foreach (var span in spans) Array.Fill(chars, ' ', span.Start, span.Length);
        foreach (string line in new string(chars).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        { string skipped = line.Trim().Trim(';').Trim(); if (skipped.Length > 0) result.SkippedLines.Add(skipped); }
        return result;
    }

    public async Task ApplyExtractionAsync(SalesGameInterview interview, SalesGameExtraction extraction)
    {
        var conn = await ConnectionAsync();
        await conn.RunInTransactionAsync(db =>
        {
            foreach (var add in extraction.Adds)
            {
                if (string.IsNullOrWhiteSpace(add.Text)) continue;
                db.Insert(new SalesGamePoint { Username = username, Text = add.Text.Trim(), Priority = add.Priority,
                    Category = add.Category.Trim(), InterviewId = interview.Id });
            }
            var updates = extraction.Updates.Select(x => x.PointId).ToHashSet();
            foreach (var change in extraction.Priorities)
            {
                if (updates.Contains(change.PointId)) continue;
                var point = db.Find<SalesGamePoint>(change.PointId);
                if (point?.Username != username || point.IsArchived) continue;
                point.Priority = change.Priority; point.UpdatedAt = DateTime.UtcNow; db.Update(point);
            }
            foreach (var change in extraction.Archives)
            {
                var point = db.Find<SalesGamePoint>(change.PointId);
                if (point?.Username != username || point.IsArchived) continue;
                point.IsArchived = true; point.UpdatedAt = DateTime.UtcNow; db.Update(point);
            }
            foreach (var change in extraction.Updates.DistinctBy(x => x.PointId))
            {
                var old = db.Find<SalesGamePoint>(change.PointId);
                if (old?.Username != username || old.ReplacedByPointId.HasValue || string.IsNullOrWhiteSpace(change.Text)) continue;
                var replacement = new SalesGamePoint { Username = username, Text = change.Text.Trim(),
                    Priority = extraction.Priorities.LastOrDefault(x => x.PointId == old.Id)?.Priority ?? old.Priority,
                    Category = old.Category, InterviewId = interview.Id, ReplacesPointId = old.Id };
                db.Insert(replacement);
                old.IsArchived = true; old.ReplacedByPointId = replacement.Id; old.UpdatedAt = DateTime.UtcNow;
                db.Update(old);
            }
            interview.ExtractionApplied = true;
            db.Update(interview);
        });
    }

    public async Task SavePointAsync(SalesGamePoint point)
    {
        var conn = await ConnectionAsync();
        point.Username = username; point.UpdatedAt = DateTime.UtcNow;
        if (point.Id == 0) await conn.InsertAsync(point); else await conn.UpdateAsync(point);
    }

    public async Task<(SalesGameExport Export, string Text)> BuildExportAsync(bool personal, int days = 30)
    {
        var conn = await ConnectionAsync();
        DateTime now = DateTime.UtcNow;
        DateTime first = DateTime.Today.AddDays(1 - days);
        string firstCode = first.ToString("yyyy-MM-dd");
        var clients = await conn.Table<Client>().Where(x => x.Username == username).ToListAsync();
        var categories = await conn.Table<ClientCategory>().Where(x => x.Username == username).ToListAsync();
        var labels = await conn.Table<LeadColorLabel>().Where(x => x.Username == username).ToListAsync();
        var lookouts = await conn.Table<Lookout>().Where(x => x.Username == username).ToListAsync();
        var active = clients.Where(x => !x.IsArchived && !x.IsExpired).ToList();
        var points = await GetPointsAsync();
        var interviews = await GetInterviewsAsync();
        var objections = await conn.Table<Objection>().Where(x => x.Username == username).ToListAsync();
        var responses = await conn.Table<ObjectionResponse>().Where(x => x.Username == username).ToListAsync();
        var calls = await conn.Table<ObjectionCall>().Where(x => x.Username == username).ToListAsync();
        var events = await conn.Table<ObjectionEvent>().Where(x => x.Username == username).ToListAsync();
        var relevantCallIds = calls.Where(x => x.LoggedAt.Date >= first).Select(x => x.Id).ToHashSet();
        var relevantEvents = events.Where(x => relevantCallIds.Contains(x.CallId)).ToList();
        var sales = await new SalesService(database).GetMonthAsync(username, null);
        var types = await new SalesService(database).GetTypesAsync(username);
        var conducts = await new SalesService(database).GetConductsAsync(username);
        var occurrences = await conn.Table<StatOccurrence>().Where(x => x.Username == username).ToListAsync();
        var pointEvents = await conn.Table<PointEvent>().Where(x => x.Username == username).ToListAsync();
        var rules = await conn.Table<RewardRule>().Where(x => x.Username == username).ToListAsync();
        var items = await conn.Table<ShiftChecklistItem>().Where(x => x.Username == username).ToListAsync();
        var checks = await conn.Table<ShiftChecklistCheck>().Where(x => x.Username == username).ToListAsync();
        var checklistNumbers = await conn.Table<ShiftChecklistNumber>().Where(x => x.Username == username).ToListAsync();
        var completions = await conn.Table<ShiftChecklistCompletion>().Where(x => x.Username == username).ToListAsync();
        var leads = active.Select(x => new Dictionary<string, object?>
        {
            ["lead_id"] = x.Id,
            ["scheduled_bucket"] = x.ScheduledDate == null ? "unscheduled" : x.ScheduledDate.Value.Date < DateTime.Today ? "overdue" : x.ScheduledDate.Value.Date == DateTime.Today ? "today" : "upcoming",
            ["days_since_call"] = x.LastCalledDate == null ? null : ClientDatabaseService.GetLocalCalendarDaysSince(x.LastCalledDate.Value),
            ["days_since_added"] = ClientDatabaseService.GetLocalCalendarDaysSince(x.CreatedAt),
            ["call_count"] = x.CallAttemptCount, ["must_call"] = x.IsMustCall,
            ["category_id"] = x.CategoryId, ["label_id"] = x.LabelId, ["lookout_id"] = x.LookoutId,
            ["status"] = x.LookoutId.HasValue ? "lookout" : "active"
        }).ToList();
        if (personal) foreach (var (row, client) in leads.Zip(active))
        { row["name"] = client.Name; row["phone_number"] = client.PhoneNumber; row["client_number"] = client.ClientNumber; row["notes"] = client.Notes; }
        var id = Guid.NewGuid().ToString("N");
        var package = new Dictionary<string, object?>
        {
            ["schema"] = "specter_sales_game_v1", ["export_id"] = id, ["snapshot_at"] = now,
            ["period_start"] = firstCode, ["period_end"] = DateTime.Today.ToString("yyyy-MM-dd"),
            ["sales_game_points"] = points.Select(x => new { id = x.Id, text = x.Text, priority = x.Priority, category = x.Category }),
            ["interviews"] = (personal ? interviews : []).Where(x => !string.IsNullOrWhiteSpace(x.Transcript))
                .Select(x => new { date = x.StartedAt, questions = x.QuestionCount, focus = x.Focus, transcript = x.Transcript }),
            ["leads"] = leads,
            ["lead_categories"] = categories.Select(x => new { id = x.Id, name = x.Name }),
            ["lead_labels"] = labels.Select(x => new { id = x.Id, name = x.Name, meaning = x.Meaning }),
            ["lookouts"] = lookouts.Select(x => new { id = x.Id, name = x.Name, description = x.Description }),
            ["daily_stats"] = occurrences.Where(x => string.CompareOrdinal(x.LocalDate, firstCode) >= 0)
                .GroupBy(x => new { x.LocalDate, x.StatCode }).Select(g => new { date = g.Key.LocalDate, stat = g.Key.StatCode, count = g.Count() }),
            ["daily_points"] = pointEvents.Where(x => string.CompareOrdinal(x.LocalDate, firstCode) >= 0)
                .GroupBy(x => x.LocalDate).Select(g => new { date = g.Key, points = g.Sum(x => x.Points) }),
            ["objections"] = objections.Select(x => new { id = x.Id, text = x.Text,
                lost = relevantEvents.Count(e => e.ObjectionId == x.Id && e.Outcome == ObjectionOutcomes.Lost),
                passed = relevantEvents.Count(e => e.ObjectionId == x.Id && e.Outcome == ObjectionOutcomes.Passed) }),
            ["responses"] = responses.Select(x => new { id = x.Id, objection_id = x.ObjectionId, text = x.Text,
                worked = relevantEvents.Count(e => e.ResponseId == x.Id && e.Outcome == ObjectionOutcomes.Passed),
                didnt_work = relevantEvents.Count(e => e.ResponseId == x.Id && e.Outcome == ObjectionOutcomes.Lost) }),
            ["sale_types"] = types.Select(x => new { id = x.Id, name = x.Name,
                count = sales.Count(s => s.Sale.Date.Date >= first && s.TypeIds.Contains(x.Id)) }),
            ["conducts"] = conducts.Select(x => new { id = x.Id, name = x.Name,
                count = sales.Count(s => s.Sale.Date.Date >= first && s.ConductIds.Contains(x.Id)) }),
            ["connected_sales"] = sales.Count(x => x.Sale.ConnectedDate?.Date >= first),
            ["point_rules"] = rules.Where(x => !x.IsDeleted),
            ["checklist_items"] = items.Where(x => !x.IsDeleted).Select(x => new { id = x.Id, section = x.Section, text = x.Text,
                completions = checks.Count(c => c.ChecklistItemId == x.Id && string.CompareOrdinal(c.LocalDate, firstCode) >= 0),
                number_total = checklistNumbers.Where(n => n.ChecklistItemId == x.Id &&
                    string.CompareOrdinal(n.LocalDate, firstCode) >= 0).Sum(n => n.Value) }),
            ["checklist_sections"] = completions.Where(x => string.CompareOrdinal(x.LocalDate, firstCode) >= 0)
                .GroupBy(x => x.Section).Select(g => new { section = g.Key, completed_days = g.Count() }),
            ["checklist_streaks"] = new[] { ShiftChecklistSections.Start, ShiftChecklistSections.End }
                .Select(section => new { section, days = Streak(completions.Where(x => x.Section == section)
                    .Select(x => x.LocalDate).ToHashSet()) }),
            ["archive_outcomes"] = clients.Where(x => x.ArchivedAt?.Date >= first).GroupBy(x => AppStrings.NormalizeArchiveOutcome(x.ArchiveOutcome))
                .Select(g => new { outcome = g.Key, count = g.Count() }),
            ["expired_count"] = clients.Count(x => x.ExpiredAt?.Date >= first)
        };
        var export = new SalesGameExport { Id = id, Username = username, SnapshotAt = now,
            LeadIdsJson = JsonSerializer.Serialize(active.Select(x => x.Id)) };
        return (export, JsonSerializer.Serialize(package, JsonOptions));
    }

    private static int Streak(HashSet<string> dates)
    {
        DateTime day = dates.Contains(DateTime.Today.ToString("yyyy-MM-dd")) ? DateTime.Today : DateTime.Today.AddDays(-1);
        int result = 0;
        while (dates.Contains(day.ToString("yyyy-MM-dd"))) { result++; day = day.AddDays(-1); }
        return result;
    }

    public async Task StoreExportAsync(SalesGameExport export) => await (await ConnectionAsync()).InsertAsync(export);

    public async Task<SalesGameRecommendations> ParseRecommendationsAsync(string text, PointsService points)
    {
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.GetProperty("schema").GetString() != "specter_sales_game_v1")
            throw new FormatException(AppStrings.SalesGameInvalidSchema);
        string exportId = root.GetProperty("export_id").GetString() ?? "";
        var export = await (await ConnectionAsync()).FindAsync<SalesGameExport>(exportId);
        if (export?.Username != username) throw new FormatException(AppStrings.SalesGameUnknownExport);
        var state = await GetStateAsync();
        if (state != null && state.ExportId != exportId)
        {
            var previous = await (await ConnectionAsync()).FindAsync<SalesGameExport>(state.ExportId);
            if (previous != null && previous.SnapshotAt > export.SnapshotAt)
                throw new FormatException(AppStrings.SalesGameOlderExport);
        }
        var ids = JsonSerializer.Deserialize<int[]>(export.LeadIdsJson)?.ToHashSet() ?? [];
        var seen = new HashSet<int>();
        var priorities = new List<SalesGameLeadSuggestion>();
        foreach (var row in root.GetProperty("lead_priorities").EnumerateArray())
        {
            int leadId = row.GetProperty("lead_id").GetInt32();
            int score = row.GetProperty("score").GetInt32();
            string reason = row.GetProperty("reason").GetString() ?? "";
            if (!ids.Contains(leadId) || !seen.Add(leadId) || score is < 0 or > 100 || reason.Length is < 1 or > 300)
                throw new FormatException(AppStrings.SalesGameInvalidPriority);
            priorities.Add(new(leadId, score, reason));
        }
        var focus = new List<SalesGameFocusSuggestion>();
        foreach (var row in root.GetProperty("focus").EnumerateArray())
        {
            string title = row.GetProperty("title").GetString() ?? "";
            string reason = row.GetProperty("reason").GetString() ?? "";
            if (title.Length is < 1 or > 100 || reason.Length is < 1 or > 300)
                throw new FormatException(AppStrings.SalesGameInvalidFocus);
            focus.Add(new(title, reason));
        }
        var commands = root.GetProperty("setup_commands");
        if (commands.ValueKind != JsonValueKind.Array) throw new FormatException(AppStrings.SalesGameInvalidCommands);
        string commandText = commands.GetArrayLength() == 0 ? "" : commands.GetRawText();
        SetupCommandPreview? commandPreview = null;
        if (commandText.Length > 0)
        {
            commandPreview = await new SetupCommandsService(database, points, username)
                .PreviewAsync(commandText);
            if (!commandPreview.IsValid) throw new FormatException(string.Join("\n", commandPreview.Errors));
        }
        return new(exportId, priorities, focus, commandText, commandPreview);
    }

    public async Task AcceptRecommendationsAsync(SalesGameRecommendations recommendations)
    {
        var conn = await ConnectionAsync();
        DateTime now = DateTime.UtcNow;
        await conn.RunInTransactionAsync(db =>
        {
            db.Execute("DELETE FROM sales_game_priorities WHERE Username = ?", username);
            db.Execute("DELETE FROM sales_game_focus WHERE Username = ?", username);
            foreach (var item in recommendations.LeadPriorities)
                db.Insert(new SalesGamePriority { Username = username, LeadId = item.LeadId, Score = item.Score,
                    Reason = item.Reason, ExportId = recommendations.ExportId, AcceptedAt = now });
            foreach (var item in recommendations.Focus)
                db.Insert(new SalesGameFocus { Username = username, Title = item.Title, Reason = item.Reason,
                    ExportId = recommendations.ExportId, AcceptedAt = now });
            db.Execute("INSERT OR REPLACE INTO sales_game_recommendation_state (Username, ExportId, AcceptedAt) VALUES (?, ?, ?)",
                username, recommendations.ExportId, now);
        });
    }

    public async Task<List<SalesGamePriority>> GetPrioritiesAsync() =>
        await (await ConnectionAsync()).Table<SalesGamePriority>().Where(x => x.Username == username).ToListAsync();
    public async Task<List<SalesGameFocus>> GetFocusAsync() =>
        await (await ConnectionAsync()).Table<SalesGameFocus>().Where(x => x.Username == username && !x.IsDismissed).ToListAsync();
    public async Task DismissFocusAsync(int id) =>
        await (await ConnectionAsync()).ExecuteAsync("UPDATE sales_game_focus SET IsDismissed = 1 WHERE Id = ? AND Username = ?", id, username);
    public async Task<SalesGameRecommendationState?> GetStateAsync() =>
        await (await ConnectionAsync()).FindAsync<SalesGameRecommendationState>(username);
}
