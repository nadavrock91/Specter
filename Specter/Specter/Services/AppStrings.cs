using System;
using System.Globalization;
using Specter.Models;

namespace Specter.Services;

public enum AppLanguage { English, Hebrew }

public static class AppStrings
{
    public const string SetChecklistPointsPromptActionCode = "set_checklist_points_prompt";
    public const string SetCalendarDayChipLimitActionCode = "set_calendar_day_chip_limit";
    public static string CommandsTitle => Language == AppLanguage.English ? "Commands" : "פקודות";
    public static string CommandInput => Language == AppLanguage.English ? "Paste a JSON array of setup commands" : "הדבק מערך JSON של פקודות הגדרה";
    public static string CommandPreview => Language == AppLanguage.English ? "Preview" : "תצוגה מקדימה";
    public static string CommandApply => Language == AppLanguage.English ? "Apply" : "החל";
    public static string CommandReferenceTitle => Language == AppLanguage.English ? "Command reference" : "מדריך פקודות";
    public static string CommandReferenceOpen => Language == AppLanguage.English ? "Open command reference" : "פתח מדריך פקודות";
    public static string CommandCopy => Language == AppLanguage.English ? "Copy Markdown" : "העתק Markdown";
    public static string CommandSave => Language == AppLanguage.English ? "Save .md file" : "שמור קובץ ‎.md";
    public static string CommandFileName => "Specter-commands.md";
    public static string CommandCopied => Language == AppLanguage.English ? "Reference copied to clipboard" : "המדריך הועתק ללוח";
    public static string CommandApplied => Language == AppLanguage.English ? "Setup commands applied" : "פקודות ההגדרה הוחלו";
    public static string CommandChanges => Language == AppLanguage.English ? "Changes" : "שינויים";
    public static string CommandDeletions => Language == AppLanguage.English ? "Deletions" : "מחיקות";
    public static string CommandErrors => Language == AppLanguage.English ? "Errors" : "שגיאות";
    public static string CommandConfirmDeletions => Language == AppLanguage.English ? "Apply these setup changes, including the listed deletions?" : "להחיל את שינויי ההגדרה, כולל המחיקות המפורטות?";
    public static string CommandPreviewAgain => Language == AppLanguage.English ? "Preview this exact text again before applying." : "יש להציג שוב תצוגה מקדימה של הטקסט הזה לפני ההחלה.";
    public static string CommandSetupChanged => Language == AppLanguage.English ? "Setup changed since the preview. Preview again." : "ההגדרות השתנו מאז התצוגה המקדימה. הצג אותן שוב.";
    public static string CommandArrayRequired => Language == AppLanguage.English ? "Enter a nonempty JSON array." : "יש להזין מערך JSON שאינו ריק.";
    public static string CommandInvalidJson => Language == AppLanguage.English ? "The pasted text is not valid JSON." : "הטקסט שהודבק אינו JSON תקין.";
    public static string CommandObjectRequired => Language == AppLanguage.English ? "Each action must be a JSON object." : "כל פעולה חייבת להיות אובייקט JSON.";
    public static string CommandUnknownAction(string code) => Language == AppLanguage.English ? $"Unknown action: {code}" : $"פעולה לא מוכרת: {code}";
    public static string CommandUnknownField(string name) => Language == AppLanguage.English ? $"Unknown field: {name}" : $"שדה לא מוכר: {name}";
    public static string CommandMissingField(string name) => Language == AppLanguage.English ? $"Missing field: {name}" : $"שדה חסר: {name}";
    public static string CommandActionError(int number, string message) => Language == AppLanguage.English ? $"Action {number}: {message}" : $"פעולה {number}: {message}";
    public static string CommandNoMatch => Language == AppLanguage.English ? "No matching item was found." : "לא נמצא פריט מתאים.";
    public static string CommandAmbiguousMatch => Language == AppLanguage.English ? "The label matches more than one item. Use an ID." : "התווית מתאימה ליותר מפריט אחד. יש להשתמש במזהה.";
    public static string CommandReferenceRequired => Language == AppLanguage.English ? "Use an item ID or exact label." : "יש להשתמש במזהה פריט או בתווית מדויקת.";
    public static string CommandTextRequired => Language == AppLanguage.English ? "Enter nonempty text." : "יש להזין טקסט שאינו ריק.";
    public static string CommandIntegerRequired => Language == AppLanguage.English ? "Enter a whole number." : "יש להזין מספר שלם.";
    public static string CommandNonNegativeRequired => Language == AppLanguage.English ? "Enter zero or a positive whole number." : "יש להזין אפס או מספר שלם חיובי.";
    public static string CommandBooleanRequired => Language == AppLanguage.English ? "Use true or false." : "יש להשתמש ב־true או ב־false.";
    public static string CommandDecimalRequired => Language == AppLanguage.English ? "Enter a number." : "יש להזין מספר.";
    public static string CommandInvalidPosition => Language == AppLanguage.English ? "Position is outside this list." : "המיקום מחוץ לרשימה הזו.";
    public static string CommandInvalidColor => Language == AppLanguage.English ? "Enter a valid hex color." : "יש להזין צבע הקסדצימלי תקין.";
    public static string CommandInvalidStat => Language == AppLanguage.English ? "Choose a tracked stat code or a number item." : "יש לבחור קוד נתון שנמדד או פריט מספרי.";
    public static string CommandNumberItemRequired => Language == AppLanguage.English ? "That checklist item is not a number item." : "פריט רשימת הבדיקה הזה אינו פריט מספרי.";
    public static string CommandInvalidValue(string value) => Language == AppLanguage.English ? $"Invalid value: {value}" : $"ערך לא תקין: {value}";
    public static string CommandAdded(string name) => Language == AppLanguage.English ? $"Add {name}" : $"הוספה: {name}";
    public static string CommandChanged(string name) => Language == AppLanguage.English ? $"Change {name}" : $"שינוי: {name}";
    public static string CommandValueChange(string name, string before, string after) => Language == AppLanguage.English ? $"Change {name}: {before} → {after}" : $"שינוי {name}: {before} ← {after}";
    public static string CommandPositionChange(string name, int position) => Language == AppLanguage.English ? $"Move {name} to position {position}" : $"העברת {name} למיקום {position}";
    public static string CommandToolbarVisibility(string name, bool visible) => Language == AppLanguage.English ? $"{(visible ? "Show" : "Hide")} toolbar item {name}" : $"{(visible ? "הצגת" : "הסתרת")} פריט סרגל הכלים {name}";
    public static string CommandHomeVisibility(string name, bool visible) => Language == AppLanguage.English ? $"{(visible ? "Show" : "Hide")} Home button {name}" : $"{(visible ? "הצגת" : "הסתרת")} כפתור דף הבית {name}";
    public static string CommandHomeFixed => Language == AppLanguage.English ? "Home is fixed in the toolbar." : "דף הבית קבוע בסרגל הכלים.";
    public static string CommandChecklistAdd(string label, string section, string type) => Language == AppLanguage.English ? $"Add {type} checklist item '{label}' to {section}" : $"הוספת פריט {type} בשם '{label}' לרשימה {section}";
    public static string CommandRewardAdd(string label) => Language == AppLanguage.English ? $"Add reward rule: {label}" : $"הוספת כלל תגמול: {label}";
    public static string CommandSettingValue(string name, string value) => Language == AppLanguage.English ? $"Set {name} to {value}" : $"הגדרת {name} ל־{value}";
    public static string CommandNoChangesApplied => Language == AppLanguage.English ? "Nothing is applied while there are errors." : "כאשר יש שגיאות, לא מוחל שום שינוי.";
    public static string CommandOperationFailed => Language == AppLanguage.English ? "The command operation failed. Check the current setup before retrying." : "פעולת הפקודות נכשלה. יש לבדוק את ההגדרה הנוכחית לפני ניסיון נוסף.";
    public static string CommandReferenceFailed => Language == AppLanguage.English ? "The command reference could not be loaded." : "לא ניתן לטעון את מדריך הפקודות.";
    public static string CommandSaveFailed => Language == AppLanguage.English ? "The Markdown file could not be saved." : "לא ניתן לשמור את קובץ ה־Markdown.";
    public static string LeadSettingsUnavailable => Language == AppLanguage.English ? "Lead settings could not be loaded." : "לא ניתן לטעון את הגדרות הלידים.";
    public static string LeadSettingsNotInitialized => Language == AppLanguage.English ? "Lead settings are not ready yet." : "הגדרות הלידים עדיין אינן מוכנות.";
    public static string CommandChecklistItemName => Language == AppLanguage.English ? "checklist item" : "פריט רשימת בדיקה";
    public static string CommandCategoryName => Language == AppLanguage.English ? "category" : "קטגוריה";
    public static string CommandRuleName => Language == AppLanguage.English ? "reward rule" : "כלל תגמול";
    public static string CommandPresetName => Language == AppLanguage.English ? "style preset" : "ערכת עיצוב";
    public static string CommandDeleted(string name) => Language == AppLanguage.English ? $"Delete {name}" : $"מחיקה: {name}";
    public static string CommandRuleDisabled(string name) => Language == AppLanguage.English ? $"Disable rule {name}" : $"השבתת כלל: {name}";
    public static string CommandStyleCleared(string name) => Language == AppLanguage.English ? $"Clear preset assignment on {name}" : $"ניקוי שיוך ערכת העיצוב של {name}";
    public static string CommandChecklistRecomputed(string section) => Language == AppLanguage.English ? $"Recheck today's {section} completion and linked awards" : $"בדיקה מחדש של השלמת רשימת {section} היום ושל התגמולים הקשורים";
    public static string CommandLlmInstruction => "You write Specter commands. Reply with one JSON array that uses only the actions and values listed below.";
    public static string CommandReferenceFormat => Language == AppLanguage.English ? "Use fixed English action codes and field names. References accept an ID or an exact current label. Preview before applying." : "יש להשתמש בקודי פעולה ובשמות שדות קבועים באנגלית. הפניה מקבלת מזהה או תווית נוכחית מדויקת. יש להציג תצוגה מקדימה לפני ההחלה.";
    public static string CommandRequiredFields => Language == AppLanguage.English ? "Required fields" : "שדות חובה";
    public static string CommandOptionalFields => Language == AppLanguage.English ? "Optional fields" : "שדות רשות";
    public static string CommandAllowedValues => Language == AppLanguage.English ? "Allowed values" : "ערכים מותרים";
    public static string CommandAllowedValuesFor(string action)
    {
        string reference = Language == AppLanguage.English
            ? "ID or exact current label" : "מזהה או תווית נוכחית מדויקת";
        string position = Language == AppLanguage.English
            ? "1-based position" : "מיקום החל מ־1";
        return action switch
        {
            "add_checklist_item" => "checklist: start_of_shift|end_of_shift; type: tick|number",
            "rename_checklist_item" or "delete_checklist_item" => $"item: {reference}",
            "change_checklist_item_type" => "type: tick|number",
            "move_checklist_item" or "move_reward_rule" or "move_style_preset" => $"position: {position}",
            "move_label" => $"label: {reference}; position: {position}",
            "move_sale_type" => $"sale_type: {reference}; position: {position}",
            "move_conduct" => $"conduct: {reference}; position: {position}",
            "add_reward_rule" => $"type: per_unit|percent_of_stat|ratio|daily_goal; trigger: live|checklist; " +
                (Language == AppLanguage.English ? "Fields by type" : "שדות לפי סוג") +
                ": per_unit(stat,points_per_unit); percent_of_stat(stat,percentage); ratio(numerator,denominator,points_per_percent); daily_goal(stat,target,target_percent,goal_points); checklist(checklist); " +
                $"stat: {string.Join("|", RewardStatCodes.Available)}|call_attempts|checklist_item:<ID>|checklist_number:<ID>|sale_type:<ID>|sale_connected_type:<ID>",
            "edit_reward_rule" => $"rule: {reference}; {CommandAllowedValuesFor("add_reward_rule")}",
            "enable_reward_rule" or "disable_reward_rule" => $"rule: {reference}",
            "delete_reward_rule" => $"rule|match: {reference}",
            "show_toolbar_item" or "hide_toolbar_item" or "show_home_button" or "hide_home_button" or
                "pin_home_button" or "unpin_home_button" =>
                $"destination: {reference} | {string.Join("|", AppToolbarConfiguration.DestinationCodes)}",
            "move_toolbar_item" or "move_home_button" => $"destination: {reference} | {string.Join("|", AppToolbarConfiguration.DestinationCodes)}; position: {position}",
            "set_home_sort" => "sort: manual|az|za",
            "add_category" => Language == AppLanguage.English ? "name: user text" : "name: טקסט שהמשתמש מזין",
            "rename_category" => $"category: {reference}",
            "add_style_preset" => "fill_color|font_color: #RGB|#RGBA|#RRGGBB|#RRGGBBAA",
            "edit_style_preset" or "delete_style_preset" => $"preset: {reference}",
            "add_label" => "fill_color|font_color: #RGB|#RGBA|#RRGGBB|#RRGGBBAA",
            "edit_label" or "delete_label" => $"label: {reference}",
            "add_sale_type" or "add_conduct" => Language == AppLanguage.English ? "name: user text" : "name: טקסט משתמש",
            "set_sale_type_amount" => $"sale_type: {reference}; amount: {(Language == AppLanguage.English ? "number" : "מספר")}",
            "clear_sale_type_amount" => $"sale_type: {reference}",
            "set_sale_type_basis" => $"sale_type: {reference}; basis: on_sale|on_connection",
            "rename_sale_type" or "delete_sale_type" => $"sale_type: {reference}",
            "rename_conduct" or "delete_conduct" => $"conduct: {reference}",
            "add_sales_game_point" or "set_sales_game_priority" => "priority: 1|2|3|4|5",
            "edit_sales_game_point" or "archive_sales_game_point" => $"point: {reference}",
            "set_setting" => $"name: {string.Join("|", LeadSetupSettingsService.SettingNames)}; value: true|false|integer",
            SetChecklistPointsPromptActionCode => "enabled: true|false",
            "set_calendar_default_tab" => "tab: leads|sales_not_connected",
            SetCalendarDayChipLimitActionCode => "limit: 1..20",
            _ => action
        };
    }
    public static string CommandStatCodes => Language == AppLanguage.English ? "Stat codes" : "קודי נתונים";
    public static string CommandChecklistCodes => Language == AppLanguage.English ? "Checklist codes" : "קודי רשימות בדיקה";
    public static string CommandToolbarCodes => Language == AppLanguage.English ? "Toolbar destination codes" : "קודי יעדים בסרגל הכלים";
    public static string CommandCurrentSetup => Language == AppLanguage.English ? "Current setup" : "הגדרה נוכחית";
    public static string CommandChecklistItems => Language == AppLanguage.English ? "Checklist items" : "פריטי רשימות בדיקה";
    public static string CommandUnavailableDeviceSettings => Language == AppLanguage.English ? "Language and privacy: not available as commands; change in the app." : "שפה ופרטיות: אינן זמינות כפקודות; יש לשנות אותן באפליקציה.";
    public static string RewardRules => Language == AppLanguage.English ? "Reward rules" : "כללי תגמול";
    public static string RewardPurpose => Language == AppLanguage.English ? "Purpose" : "מטרה";
    public static string RewardSaleTypeStatName(string name, bool connected) => Language == AppLanguage.English
        ? connected ? $"Connected sale type: {name}" : $"Sale type: {name}"
        : connected ? $"סוג מכירה שחוברה: {name}" : $"סוג מכירה: {name}";
    public static string RewardPurposeLine(string purpose) => Language == AppLanguage.English
        ? $"Purpose: {purpose}" : $"מטרה: {purpose}";
    public static string RewardDiscussionHelp => Language == AppLanguage.English
        ? "Copy the package, discuss it in your LLM chat, ask for final commands, then paste them here."
        : "העתק את החבילה, דון בה בצ׳אט עם מודל שפה, בקש פקודות סופיות והדבק אותן כאן.";
    public static string RewardDiscussionCopy => Language == AppLanguage.English
        ? "Copy discussion package" : "העתק חבילת דיון";
    public static string RewardDiscussionPaste => Language == AppLanguage.English
        ? "Paste LLM suggestions" : "הדבק הצעות ממודל שפה";
    public static string RewardDiscussionPreview => Language == AppLanguage.English
        ? "Review discussion package" : "סקירת חבילת הדיון";
    public static string RewardDiscussionWarnings => Language == AppLanguage.English
        ? "Other command actions in this paste" : "פקודות אחרות בהדבקה הזאת";
    public static string RewardDiscussionOtherAction(int index, string action) => Language == AppLanguage.English
        ? $"Command {index}: {action} is not a reward-rule action. Review it before applying."
        : $"פקודה {index}: {action} אינה פעולה של כלל תגמול. יש לבדוק אותה לפני ההחלה.";
    public static string RewardDiscussionInstruction => Language == AppLanguage.English
        ? "You are helping me design the points game for my phone sales work. Discuss what each rule encourages or might accidentally encourage, what behavior is missing, and suggest changes. You may suggest rules on specific checklist items. Only use stats listed below. When I ask for final changes, reply with one JSON array of Specter commands using only the reward-rule actions and fields listed below."
        : "עזור לי לתכנן את משחק הנקודות לעבודת המכירות הטלפונית שלי. דון במה שכל כלל מעודד, בהשפעות לא רצויות ובמה שחסר, והצע שינויים. אפשר להציע כללים לפריטי רשימת בדיקה מסוימים. השתמש רק בנתונים שלמטה. כשאבקש שינויים סופיים, השב במערך JSON אחד של פקודות Specter, ורק בפעולות ובשדות של כללי ניקוד המפורטים למטה.";
    public static string RewardAlignmentInstruction => Language == AppLanguage.English
        ? "Use the Alignment windows below to suggest weight changes for rules marked review. Correlation is an association, not proof of cause. Give final changes only as reward-rule Commands in the listed JSON format."
        : "השתמש בנתוני ההתאמה שלמטה כדי להציע שינויי משקל לכללים המסומנים review. מתאם מעיד על קשר, לא על סיבתיות. הצג שינויים סופיים רק כפקודות של כללי ניקוד בפורמט ה־JSON המפורט.";
    public static string RewardRuleSetMissing => Language == AppLanguage.English
        ? "The rule set is no longer available." : "ערכת הכללים אינה זמינה עוד.";
    public static string RewardRuleSetCurrent(int number) => Language == AppLanguage.English
        ? $"Current rule set: {AppLayout.FixedText(number)}"
        : $"ערכת כללים נוכחית: {AppLayout.FixedText(number)}";
    public static string RuleSetCompareTitle => Language == AppLanguage.English
        ? "Compare with a rule set" : "השוואה לפי ערכת כללים";
    public static string RuleSetChoose => Language == AppLanguage.English
        ? "Rule set" : "ערכת כללים";
    public static string RuleSetAllTime => Language == AppLanguage.English
        ? "All time" : "כל הזמנים";
    public static string RuleSetActual(int points) => Language == AppLanguage.English
        ? $"Actual: {AppLayout.FixedText(points)}" : $"בפועל: {AppLayout.FixedText(points)}";
    public static string RuleSetRescored(int points) => Language == AppLanguage.English
        ? $"With set: {AppLayout.FixedText(points)}" : $"לפי הערכה: {AppLayout.FixedText(points)}";
    public static string RuleSetPartialRules(string rules) => Language == AppLanguage.English
        ? $"Partial: {rules}" : $"חלקי: {rules}";
    public static string RuleSetPresent => Language == AppLanguage.English
        ? "present" : "היום";
    public static string RuleSetFirstAverage => Language == AppLanguage.English
        ? "First-half points per working day" : "נקודות ליום עבודה בחצי הראשון";
    public static string RuleSetSecondAverage => Language == AppLanguage.English
        ? "Second-half points per working day" : "נקודות ליום עבודה בחצי השני";
    public static string RuleSetAverageChange => Language == AppLanguage.English
        ? "Change" : "שינוי";
    public static string RuleSetNoAverage => Language == AppLanguage.English
        ? "No comparable working days" : "אין ימי עבודה בני השוואה";
    public static string RuleSetHistoryTitle => Language == AppLanguage.English
        ? "Rule sets" : "ערכות כללים";
    public static string RuleSetSummary(int number, string from, string until, int count) =>
        Language == AppLanguage.English
            ? $"Set {AppLayout.FixedText(number)} · {from}–{until} · {AppLayout.FixedText(count)} rules"
            : $"ערכה {AppLayout.FixedText(number)} · {from}–{until} · {AppLayout.FixedText(count)} כללים";
    public static string RuleSetNoPrevious => Language == AppLanguage.English
        ? "First recorded set" : "הערכה הראשונה שנרשמה";
    public static string RuleSetFallbackName(string type, string stat) =>
        $"{type}: {stat}";
    public static string RuleSetSetNumber(int number) => Language == AppLanguage.English
        ? $"Set {AppLayout.FixedText(number)}" : $"ערכה {AppLayout.FixedText(number)}";
    public static string RuleSetCompareTwo => Language == AppLanguage.English
        ? "Compare two sets" : "השוואה בין שתי ערכות";
    public static string RuleSetSetA => Language == AppLanguage.English
        ? "Set A" : "ערכה א׳";
    public static string RuleSetSetB => Language == AppLanguage.English
        ? "Set B" : "ערכה ב׳";
    public static string RuleSetCompareUnavailable => Language == AppLanguage.English
        ? "Comparison becomes available after the first rule change."
        : "השוואה תהיה זמינה לאחר השינוי הראשון בכלל ניקוד.";
    public static string RuleSetNoDifferences => Language == AppLanguage.English
        ? "No rule differences" : "אין הבדלים בין הכללים";
    public static string RuleSetTotalPoints => Language == AppLanguage.English
        ? "Re-scored points" : "נקודות בחישוב מחדש";
    public static string RuleSetKnownSubtotal(int points) => Language == AppLanguage.English
        ? $"Known subtotal: {AppLayout.FixedText(points)} (partial)"
        : $"סכום חלקי ידוע: {AppLayout.FixedText(points)} (חלקי)";
    public static string RuleSetDailyToggle(int days, bool expanded) => Language == AppLanguage.English
        ? $"{(expanded ? "Hide" : "Show")} daily breakdown ({AppLayout.FixedText(days)} days)"
        : $"{(expanded ? "הסתר" : "הצג")} פירוט יומי ({AppLayout.FixedText(days)} ימים)";
    public static string RuleSetPartialExplanation => Language == AppLanguage.English
        ? "Partial days lack earlier source data for the named rules and are excluded from working-day averages."
        : "בימים חלקיים חסרים נתוני מקור מוקדמים עבור הכללים המצוינים, והם אינם נכללים בממוצעי ימי העבודה.";
    public static string RuleSetChangeSummary(int added, int removed, int reweighted, int changed)
    {
        var parts = new List<string>();
        if (added > 0) parts.Add(Language == AppLanguage.English
            ? $"+{AppLayout.FixedText(added)} added" : $"+{AppLayout.FixedText(added)} נוספו");
        if (removed > 0) parts.Add(Language == AppLanguage.English
            ? $"{AppLayout.FixedText(removed)} removed" : $"{AppLayout.FixedText(removed)} הוסרו");
        if (reweighted > 0) parts.Add(Language == AppLanguage.English
            ? $"{AppLayout.FixedText(reweighted)} reweighted" : $"{AppLayout.FixedText(reweighted)} שונו במשקל");
        if (changed > 0) parts.Add(Language == AppLanguage.English
            ? $"{AppLayout.FixedText(changed)} changed" : $"{AppLayout.FixedText(changed)} שונו");
        return parts.Count == 0 ? RuleSetNoDifferences : string.Join(", ", parts);
    }
    public static string RuleSetAddedLine(string name, string details) => Language == AppLanguage.English
        ? $"Added: {name} — {details}" : $"נוסף: {name} — {details}";
    public static string RuleSetRemovedLine(string name, string details) => Language == AppLanguage.English
        ? $"Removed: {name} — {details}" : $"הוסר: {name} — {details}";
    public static string RuleSetReweightedLine(string name, string before, string after) =>
        Language == AppLanguage.English
            ? $"Reweighted: {name} · {before} → {after}"
            : $"שונה משקל: {name} · {before} → {after}";
    public static string RuleSetChangedLine(string before, string after) => Language == AppLanguage.English
        ? $"Changed: {before} → {after}" : $"שונה: {before} → {after}";
    public static string RuleSetRuleDescriptor(string name, string details) =>
        $"{name}: {details}";
    public static string RuleSetUnavailableSaleType => Language == AppLanguage.English
        ? "Unavailable sale type" : "סוג מכירה שאינו זמין";
    public static string RuleSetUnavailableChecklistNumber => Language == AppLanguage.English
        ? "Unavailable checklist number" : "ערך מספרי מרשימת בדיקה שאינו זמין";
    public static string RuleSetUnavailableRule => Language == AppLanguage.English
        ? "Unavailable rule" : "כלל שאינו זמין";
    public static string RuleSetUnavailableStat => Language == AppLanguage.English
        ? "Unavailable stat" : "נתון שאינו זמין";
    public static string RuleSetRuleWithOrder(string details, int position) => Language == AppLanguage.English
        ? $"{details} · position {AppLayout.FixedText(position)}"
        : $"{details} · מיקום {AppLayout.FixedText(position)}";
    public static string RewardStatMeaning(string code, string userLabel = "") =>
        Language == AppLanguage.English ? code switch
        {
            "call_attempt" => "A recorded call attempt, including calls without a lead.",
            "lead_added" => "A lead added to the active list.",
            "archived_sold" => "A lead archived with the Sold outcome.",
            "archived_not_sold" => "A lead archived with the Not sold outcome.",
            "archived_not_a_lead" => "A lead archived as Not a lead.",
            "archived_sold_by_another" => "A lead archived as Sold by another.",
            "archived_auto_no_contact" => "A lead archived automatically after no contact.",
            "archived_unknown" => "A lead archived with an unknown outcome.",
            "objection_call" => "A call in which objections were recorded.",
            "objection_logged" => "An objection recorded on a call.",
            "response_worked" => "A response marked as having worked.",
            "response_did_not_work" => "A response marked as not having worked.",
            "checklist_start_completed" => "Start-of-shift checklist completed.",
            "checklist_end_completed" => "End-of-shift checklist completed.",
            "sale_made" => "One sale on its sale date, including sales created by archiving a lead as Sold. A rule on archived_sold as well can award twice for the same sale.",
            "sale_connected" => "One sale marked connected on its connected date.",
            _ when code.StartsWith(RewardStatCodes.SaleConnectedTypePrefix, StringComparison.Ordinal) =>
                $"A connected sale of type {userLabel}, on its connected date.",
            _ when code.StartsWith(RewardStatCodes.SaleTypePrefix, StringComparison.Ordinal) =>
                $"A sale of type {userLabel}, on its sale date.",
            _ when RewardStatCodes.TryGetChecklistNumberId(code, out _) =>
                $"The number entered for checklist item: {userLabel}.",
            _ when RewardStatCodes.TryGetChecklistItemId(code, out _) =>
                $"One tick or entered number for checklist item: {userLabel}, on that day.",
            _ => code
        } : code switch
        {
            "call_attempt" => "ניסיון שיחה שנרשם, גם ללא ליד.",
            "lead_added" => "ליד שנוסף לרשימה הפעילה.",
            "archived_sold" => "ליד שהועבר לארכיון בתוצאת נמכר.",
            "archived_not_sold" => "ליד שהועבר לארכיון בתוצאת לא נמכר.",
            "archived_not_a_lead" => "ליד שהועבר לארכיון בתוצאת לא ליד.",
            "archived_sold_by_another" => "ליד שהועבר לארכיון בתוצאת נמכר בידי אחר.",
            "archived_auto_no_contact" => "ליד שהועבר לארכיון אוטומטית ללא קשר.",
            "archived_unknown" => "ליד שהועבר לארכיון עם תוצאה לא ידועה.",
            "objection_call" => "שיחה שבה נרשמו התנגדויות.",
            "objection_logged" => "התנגדות שנרשמה בשיחה.",
            "response_worked" => "תגובה שסומנה כמוצלחת.",
            "response_did_not_work" => "תגובה שסומנה כלא מוצלחת.",
            "checklist_start_completed" => "רשימת תחילת המשמרת הושלמה.",
            "checklist_end_completed" => "רשימת סוף המשמרת הושלמה.",
            "sale_made" => "מכירה אחת בתאריך המכירה, כולל מכירה שנוצרה מארכוב ליד כנמכר. כלל נוסף על archived_sold עשוי להעניק נקודות פעמיים על אותה מכירה.",
            "sale_connected" => "מכירה אחת שסומנה כחוברה, בתאריך החיבור שלה.",
            _ when code.StartsWith(RewardStatCodes.SaleConnectedTypePrefix, StringComparison.Ordinal) =>
                $"מכירה שחוברה מסוג {userLabel}, בתאריך החיבור.",
            _ when code.StartsWith(RewardStatCodes.SaleTypePrefix, StringComparison.Ordinal) =>
                $"מכירה מסוג {userLabel}, בתאריך המכירה.",
            _ when RewardStatCodes.TryGetChecklistNumberId(code, out _) =>
                $"המספר שהוזן בפריט רשימת הבדיקה: {userLabel}.",
            _ when RewardStatCodes.TryGetChecklistItemId(code, out _) =>
                $"סימון אחד או מספר שהוזן בפריט רשימת הבדיקה: {userLabel}, באותו יום.",
            _ => code
        };
    public static string RewardAddRule => Language == AppLanguage.English ? "Add rule" : "הוסף כלל";
    public static string RewardTodayBreakdown => Language == AppLanguage.English ? "Today's points by rule" : "נקודות היום לפי כלל";
    public static string RewardTodayProgress => Language == AppLanguage.English ? "Today's rule values and progress" : "ערכי הכללים וההתקדמות היום";
    public static string RewardNoRules => Language == AppLanguage.English ? "No rules yet" : "אין כללים עדיין";
    public static string RewardChooseStat => Language == AppLanguage.English ? "Choose a tracked stat" : "בחר נתון שנמדד";
    public static string RewardChooseTrigger => Language == AppLanguage.English ? "Choose when to award points" : "בחר מתי להעניק נקודות";
    public static string RewardChooseChecklist => Language == AppLanguage.English ? "Choose a checklist" : "בחר רשימת בדיקה";
    public static string RewardPointsPerUnit => Language == AppLanguage.English ? "Points per unit (whole number)" : "נקודות ליחידה (מספר שלם)";
    public static string RewardChooseType => Language == AppLanguage.English ? "Choose rule type" : "בחר סוג כלל";
    public static string RewardTypePerUnit => Language == AppLanguage.English ? "Points per unit" : "נקודות ליחידה";
    public static string RewardTypePercent => Language == AppLanguage.English ? "Percent of a stat" : "אחוז מנתון";
    public static string RewardTypeRatio => Language == AppLanguage.English ? "Ratio between two stats" : "יחס בין שני נתונים";
    public static string RewardTypeGoal => Language == AppLanguage.English ? "Daily goal" : "יעד יומי";
    public static string RewardChooseNumerator => Language == AppLanguage.English ? "Choose numerator stat" : "בחר נתון מונה";
    public static string RewardChooseDenominator => Language == AppLanguage.English ? "Choose denominator stat" : "בחר נתון מכנה";
    public static string RewardPercentage => Language == AppLanguage.English ? "Percentage of stat" : "אחוז מהנתון";
    public static string RewardPointsPerPercentagePoint => Language == AppLanguage.English ? "Points per percentage point" : "נקודות לכל נקודת אחוז";
    public static string RewardMinimumPercentage => Language == AppLanguage.English ? "Minimum percentage (optional)" : "אחוז מינימלי (רשות)";
    public static string RewardMaximumPercentage => Language == AppLanguage.English ? "Maximum percentage (optional; blank means no cap)" : "אחוז מרבי (רשות; ריק פירושו ללא תקרה)";
    public static string ChecklistNumberStatName(string label, int id) => Language == AppLanguage.English
        ? $"{label} (number #{id})" : $"{label} (מספר #{AppLayout.FixedText(id)})";
    public static string ChecklistItemStatName(string label, string section) => Language == AppLanguage.English
        ? $"{(section == ShiftChecklistSections.Start ? "Start" : "End")}: {label}"
        : $"{(section == ShiftChecklistSections.Start ? "תחילת משמרת" : "סוף משמרת")}: {label}";
    public static string ChecklistItemStatPickerName(string label, string section, int id) =>
        $"{ChecklistItemStatName(label, section)} (#{AppLayout.FixedText(id)})";
    public static string ChecklistItemPoints => Language == AppLanguage.English ? "Points (optional)" : "נקודות (רשות)";
    public static string AddChecklistItemTitle => Language == AppLanguage.English
        ? "Add checklist item" : "הוספת פריט לרשימת בדיקה";
    public static string ChecklistItemDoNotAskPoints => Language == AppLanguage.English
        ? "Don't ask for points when creating items" : "אל תשאל על נקודות בעת יצירת פריטים";
    public static string AskChecklistItemPointsSetting => Language == AppLanguage.English
        ? "Ask for points when creating checklist items" : "שאל על נקודות בעת יצירת פריטים ברשימת בדיקה";
    public static string ChecklistItemSeveralRules => Language == AppLanguage.English ? "Several rules" : "כמה כללים";
    public static string ChecklistItemOpenRules => Language == AppLanguage.English ? "Open points rules" : "פתח כללי ניקוד";
    public static string ChecklistItemSeveralRulesAction => Language == AppLanguage.English
        ? "Several rules · Open points rules" : "כמה כללים · פתח כללי ניקוד";
    public static string ChecklistItemPointsBadge(int points) => $"+{AppLayout.FixedText(points)}";
    public static string ChecklistItemPointsInvalid => Language == AppLanguage.English
        ? "Enter a whole number of points or leave it blank." : "יש להזין מספר שלם של נקודות או להשאיר ריק.";
    public static string RuleSetUnavailableChecklistItem => Language == AppLanguage.English
        ? "Removed checklist item" : "פריט רשימת בדיקה שהוסר";
    public static string ChecklistChooseItemType => Language == AppLanguage.English ? "Choose item type" : "בחר סוג פריט";
    public static string ChecklistTickItem => Language == AppLanguage.English ? "Tick item" : "פריט סימון";
    public static string ChecklistNumberItem => Language == AppLanguage.English ? "Number item" : "פריט מספרי";
    public static string ChecklistNumberPlaceholder => Language == AppLanguage.English ? "Number" : "מספר";
    public static string ChecklistNumberInvalid => Language == AppLanguage.English
        ? "Enter a whole number of zero or more." : "יש להזין מספר שלם שאינו שלילי.";
    public static string ChecklistRulesAffectedTitle => Language == AppLanguage.English
        ? "Linked reward rules" : "כללי תגמול מקושרים";
    public static string ChecklistRulesAffected(string rules) => Language == AppLanguage.English
        ? $"These rules will be disabled:\n{rules}" : $"הכללים האלה יושבתו:\n{rules}";
    public static string RewardFlatBonus => Language == AppLanguage.English ? "Bonus when minimum is reached (whole points)" : "בונוס בהגעה למינימום (נקודות שלמות)";
    public static string RewardDailyTarget => Language == AppLanguage.English ? "Daily target count" : "מספר יעד יומי";
    public static string RewardGoalThreshold => Language == AppLanguage.English ? "Percentage of target to reach" : "אחוז מהיעד שיש להגיע אליו";
    public static string RewardGoalPoints => Language == AppLanguage.English ? "Points when reached (whole number)" : "נקודות בהגעה ליעד (מספר שלם)";
    public static string RewardNumberInvalid => Language == AppLanguage.English ? "Enter a valid number." : "יש להזין מספר תקין.";
    public static string RewardTargetInvalid => Language == AppLanguage.English ? "Enter a target count greater than zero." : "יש להזין יעד גדול מאפס.";
    public static string RewardTypeName(string code) => code switch
    {
        "percent_of_stat" => RewardTypePercent,
        "ratio" => RewardTypeRatio,
        "daily_goal" => RewardTypeGoal,
        _ => RewardTypePerUnit
    };
    public static string RewardRuleDetails(string type, string stat, string denominator,
        string percentage, string rate, string minimum, int bonus, int target,
        int goalPoints, int perUnit, string maximum = "")
    {
        if (Language == AppLanguage.English)
            return type switch
            {
                "percent_of_stat" => $"{stat}: {percentage}% of today's count",
                "ratio" => $"{stat} / {denominator}: {RewardPointsRate(rate)}" +
                    (minimum.Length == 0 ? "" : $" at least {minimum}%" + (bonus == 0 ? "" : $", bonus {RewardPointsTotal(bonus)}")) +
                    (maximum.Length == 0 ? "" : $", capped at {maximum}%"),
                "daily_goal" => $"{stat}: {RewardPointsTotal(goalPoints)} at {percentage}% of {target}",
                _ => $"{stat}: {RewardPointsEach(perUnit)}"
            };
        return type switch
        {
            "percent_of_stat" => $"{stat}: {percentage}% מהכמות היומית",
            "ratio" => $"{stat} / {denominator}: {RewardPointsRate(rate)}" +
                (minimum.Length == 0 ? "" : $" לפחות {minimum}%" + (bonus == 0 ? "" : $", בונוס {RewardPointsTotal(bonus)}")) +
                (maximum.Length == 0 ? "" : $", תקרה {maximum}%"),
            "daily_goal" => $"{stat}: {RewardPointsTotal(goalPoints)} ב-{percentage}% מתוך {target}",
            _ => $"{stat}: {RewardPointsEach(perUnit)}"
        };
    }
    public static string RewardPointsEach(int points) => Language == AppLanguage.English
        ? $"{points} {(points == 1 ? "point" : "points")} each"
        : points == 1 ? "נקודה אחת ליחידה" : $"{points} נקודות ליחידה";
    public static string RewardPointsTotal(int points) => Language == AppLanguage.English
        ? $"{points} {(points == 1 ? "point" : "points")}"
        : points == 1 ? "נקודה אחת" : $"{points} נקודות";
    public static string RewardPointsRate(string rate)
    {
        bool singular = decimal.TryParse(rate, NumberStyles.Float,
            CultureInfo.InvariantCulture, out var value) && value == 1;
        return Language == AppLanguage.English
            ? $"{rate} {(singular ? "point" : "points")} per %"
            : singular ? "נקודה אחת לכל אחוז" : $"{rate} נקודות לכל אחוז";
    }
    public static string RewardDisabledProgress(string line) =>
        $"{line} · {RewardDisabled}";
    public static string RewardRuleWithStatus(string details, string trigger, bool enabled) =>
        $"{details} · {trigger} · {(enabled ? RewardEnabled : RewardDisabled)}";
    public static string RewardDailyAwardDetails(string type, string stat, int numerator,
        string denominator, int denominatorCount, string ratio, int target, int points,
        string percentage, string rate, string targetPercentage, string maximum = "") =>
        Language == AppLanguage.English
            ? type switch
            {
                "percent_of_stat" => $"{stat}: {numerator} × {percentage}% = {RewardPointsTotal(points)}",
                "ratio" => $"{stat} {numerator} / {denominator} {denominatorCount} = {RewardRatioValue(numerator, denominatorCount, ratio, maximum)} × {RewardPointsRate(rate)} → {RewardPointsTotal(points)}",
                "daily_goal" => $"{stat}: {numerator}/{target} ({RewardTargetProgress(numerator, target)}%; goal {targetPercentage}%) = {RewardPointsTotal(points)}",
                _ => $"{stat} {numerator}: {RewardPointsTotal(points)}"
            }
            : type switch
            {
                "percent_of_stat" => $"{stat}: {numerator} × {percentage}% = {RewardPointsTotal(points)}",
                "ratio" => $"{stat} {numerator} / {denominator} {denominatorCount} = {RewardRatioValue(numerator, denominatorCount, ratio, maximum)} × {RewardPointsRate(rate)} → {RewardPointsTotal(points)}",
                "daily_goal" => $"{stat}: {numerator}/{target} ({RewardTargetProgress(numerator, target)}%; יעד {targetPercentage}%) = {RewardPointsTotal(points)}",
                _ => $"{stat} {numerator}: {RewardPointsTotal(points)}"
            };
    private static string RewardTargetProgress(int count, int target) => target > 0
        ? (100m * count / target).ToString("0.##", CultureInfo.InvariantCulture) : "0";
    private static string RewardRatioDisplay(string ratio) =>
        decimal.TryParse(ratio, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value.ToString("0.##", CultureInfo.InvariantCulture) : "0";
    private static string RewardRatioValue(int numerator, int denominator,
        string effective, string maximum)
    {
        string shown = RewardRatioDisplay(effective) + "%";
        if (denominator <= 0 || maximum.Length == 0) return shown;
        decimal raw = 100m * numerator / denominator;
        if (!decimal.TryParse(effective, NumberStyles.Float,
            CultureInfo.InvariantCulture, out decimal capped) || raw <= capped)
            return shown;
        return Language == AppLanguage.English
            ? $"{raw.ToString("0.##", CultureInfo.InvariantCulture)}% → {shown} cap"
            : $"{raw.ToString("0.##", CultureInfo.InvariantCulture)}% → תקרה {shown}";
    }
    public static string RewardTodayProgressLine(string type, string stat, int units,
        string denominator, int denominatorCount, string ratioPercent,
        int targetCount, string goalProgressPercent, string thresholdPercent,
        string percentage, string rate, int pointsPerUnit,
        int calculatedPoints, int awardedPoints, string trigger,
        string maximum = "")
    {
        string value = Language == AppLanguage.English
            ? type switch
            {
                "percent_of_stat" => $"{stat}: {units} × {percentage}%",
                "ratio" => $"{stat} {units} / {denominator} {denominatorCount} = {RewardRatioValue(units, denominatorCount, ratioPercent, maximum)} × {RewardPointsRate(rate)}",
                "daily_goal" => $"{stat}: {units}/{targetCount} ({RewardRatioDisplay(goalProgressPercent)}%; goal {thresholdPercent}%)",
                _ => $"{stat}: {units} × {pointsPerUnit}"
            }
            : type switch
            {
                "percent_of_stat" => $"{stat}: {units} × {percentage}%",
                "ratio" => $"{stat} {units} / {denominator} {denominatorCount} = {RewardRatioValue(units, denominatorCount, ratioPercent, maximum)} × {RewardPointsRate(rate)}",
                "daily_goal" => $"{stat}: {units}/{targetCount} ({RewardRatioDisplay(goalProgressPercent)}%; יעד {thresholdPercent}%)",
                _ => $"{stat}: {units} × {pointsPerUnit}"
            };
        string result = Language == AppLanguage.English
            ? $"{value} · {(trigger == "checklist" ? "would award" : "calculated")} {RewardPointsTotal(calculatedPoints)} · awarded {RewardPointsTotal(awardedPoints)}"
            : $"{value} · {(trigger == "checklist" ? "יעניק" : "חושב")} {RewardPointsTotal(calculatedPoints)} · הוענקו {RewardPointsTotal(awardedPoints)}";
        return result;
    }
    public static string RewardEnabled => Language == AppLanguage.English ? "Enabled" : "פעיל";
    public static string RewardDisabled => Language == AppLanguage.English ? "Disabled" : "כבוי";
    public static string RewardDeleteRule => Language == AppLanguage.English ? "Delete rule? Past awards stay unchanged." : "למחוק את הכלל? התגמולים הקודמים לא ישתנו.";
    public static string RewardRuleMissing => Language == AppLanguage.English ? "The reward rule no longer exists." : "כלל התגמול כבר לא קיים.";
    public static string RewardRuleInvalid => Language == AppLanguage.English ? "Choose valid rule values, stats, trigger, and checklist." : "יש לבחור ערכי כלל, נתונים, תנאי ורשימת בדיקה תקינים.";
    public static string RewardServiceUnavailable => Language == AppLanguage.English ? "Points service is unavailable." : "שירות הנקודות אינו זמין.";
    public static string RewardLive => Language == AppLanguage.English ? "Live" : "מיידי";
    public static string RewardOnChecklist => Language == AppLanguage.English ? "On checklist completion" : "בהשלמת רשימת בדיקה";
    public static string RewardChecklistPreview => Language == AppLanguage.English ? "Points when this checklist is complete today" : "נקודות כשהרשימה הזו מושלמת היום";
    public static string RewardNoChecklistRules => Language == AppLanguage.English ? "No reward rules linked to this checklist" : "אין כללי תגמול המקושרים לרשימה הזו";
    public static string RewardRuleLine(string stat, int points, string trigger, bool enabled) =>
        RewardRuleWithStatus($"{stat}: {RewardPointsEach(points)}", trigger, enabled);
    public static string RewardAwardLine(string stat, int units, int pointsPerUnit, int totalPoints) =>
        $"{stat}: {units} × {pointsPerUnit} = {RewardPointsTotal(totalPoints)}";
    public static string RewardStatName(string code) => code switch
    {
        "sale_made" => Language == AppLanguage.English ? "Sales made" : "מכירות שבוצעו",
        "sale_connected" => Language == AppLanguage.English ? "Sales connected" : "מכירות שחוברו",
        "call_attempt" => Language == AppLanguage.English ? "Call attempts" : "ניסיונות שיחה",
        "lead_added" => Language == AppLanguage.English ? "Leads added" : "לידים שנוספו",
        "archived_sold" => Language == AppLanguage.English ? "Leads sold" : "לידים שנמכרו",
        "archived_not_sold" => Language == AppLanguage.English ? "Archived: not sold" : "ארכיון: לא נמכר",
        "archived_not_a_lead" => Language == AppLanguage.English ? "Archived: not a lead" : "ארכיון: לא ליד",
        "archived_sold_by_another" => Language == AppLanguage.English ? "Archived: sold by another" : "ארכיון: נמכר בידי אחר",
        "archived_auto_no_contact" => Language == AppLanguage.English ? "Archived: no contact" : "ארכיון: ללא קשר",
        "archived_unknown" => Language == AppLanguage.English ? "Archived: unknown outcome" : "ארכיון: תוצאה לא ידועה",
        "objection_call" => Language == AppLanguage.English ? "Objection calls" : "שיחות התנגדות",
        "objection_logged" => Language == AppLanguage.English ? "Objections logged" : "התנגדויות שנרשמו",
        "response_worked" => Language == AppLanguage.English ? "Responses that worked" : "תגובות שהצליחו",
        "response_did_not_work" => Language == AppLanguage.English ? "Responses that did not work" : "תגובות שלא הצליחו",
        "checklist_start_completed" => Language == AppLanguage.English ? "Start checklist completed" : "רשימת תחילת משמרת הושלמה",
        "checklist_end_completed" => Language == AppLanguage.English ? "End checklist completed" : "רשימת סוף משמרת הושלמה",
        _ => code
    };
    public static string SyncServerChanged => Language == AppLanguage.English
        ? "Another device uploaded since your last sync. Download first, or overwrite the server anyway."
        : "מכשיר אחר העלה נתונים מאז הסנכרון האחרון שלך. הורד תחילה, או דרוס את השרת בכל זאת.";
    public static string SyncLocalChanges => Language == AppLanguage.English
        ? "Local changes not uploaded will be lost. Download anyway?"
        : "שינויים מקומיים שלא הועלו יאבדו. להוריד בכל זאת?";
    public static string SyncOverwriteAnyway => Language == AppLanguage.English
        ? "Overwrite anyway" : "דרוס בכל זאת";
    public static string SyncDiscardAndDownload => Language == AppLanguage.English
        ? "Discard and download" : "מחק והורד";
    public static string SyncUploading => Language == AppLanguage.English
        ? "Uploading…" : "מעלה…";
    public static string SyncDownloading => Language == AppLanguage.English
        ? "Downloading…" : "מוריד…";
    public static string SyncMissingServerVersion => Language == AppLanguage.English
        ? "The server did not provide a snapshot version. Sync was not installed."
        : "השרת לא סיפק גרסת עותק. הסנכרון לא הותקן.";
    public static string SyncOlderSchemaUpgraded => Language == AppLanguage.English
        ? "Snapshot downloaded. Its older database schema was upgraded on this device."
        : "העותק הורד. מבנה מסד הנתונים הישן עודכן במכשיר זה.";
    public static string FreshSyncNeeded => Language == AppLanguage.English
        ? "This snapshot has an older database schema and will be upgraded on this device."
        : "לעותק הזה יש מבנה מסד נתונים ישן והוא יעודכן במכשיר זה.";
    public static string SyncTitle => Language == AppLanguage.English ? "Sync" : "סנכרון";
    public static string SyncLockAfterUpload => Language == AppLanguage.English
        ? "Lock this device after upload" : "נעל מכשיר זה לאחר העלאה";
    public static string SyncLockedAfterUpload => Language == AppLanguage.English
        ? "Uploaded. This device is locked so changes are made on the other device."
        : "הנתונים הועלו. מכשיר זה נעול כדי לבצע שינויים במכשיר האחר.";
    public static string SyncUnlock => Language == AppLanguage.English ? "Unlock" : "בטל נעילה";
    public static string SyncUnlockWarning => Language == AppLanguage.English
        ? "The other device may have newer changes. Unlock without downloading?"
        : "ייתכן שבמכשיר האחר יש שינויים חדשים יותר. לבטל נעילה ללא הורדה?";
    public static string SyncUnlockDeleteFailed(string reason) => Language == AppLanguage.English
        ? $"Could not remove this device's upload lock: {reason}"
        : $"לא ניתן להסיר את נעילת ההעלאה של מכשיר זה: {reason}";
    public static string SyncCloseSpecterTools => Language == AppLanguage.English
        ? "Close SpecterTools and try again." : "סגור את SpecterTools ונסה שוב.";
    public static string SyncRestartSpecterToolsManually => Language == AppLanguage.English
        ? "Download completed, but SpecterTools could not restart. Open it manually."
        : "ההורדה הושלמה, אך לא ניתן היה להפעיל מחדש את SpecterTools. פתח אותו ידנית.";
    public static string ToolsLockedAfterUpload => Language == AppLanguage.English
        ? "Locked after upload. Open Specter to download or unlock."
        : "נעול לאחר העלאה. פתח את Specter כדי להוריד או לבטל נעילה.";
    public static string SyncImport => Language == AppLanguage.English ? "Import from Another Device" : "ייבוא ממכשיר אחר";
    public static string SyncServerUrl => Language == AppLanguage.English ? "Sync server URL (HTTPS)" : "כתובת שרת הסנכרון (HTTPS)";
    public static string SyncUsername => Language == AppLanguage.English ? "Sync username" : "שם משתמש לסנכרון";
    public static string SyncPassword => Language == AppLanguage.English ? "Sync password" : "סיסמת סנכרון";
    public static string SyncDatabasePassword => Language == AppLanguage.English ? "Specter login password" : "סיסמת הכניסה ל-Specter";
    public static string SyncDatabasePasswordRequired => Language == AppLanguage.English ? "Enter the Specter login password." : "יש להזין את סיסמת הכניסה ל-Specter.";
    public static string SyncSaveCredentials => Language == AppLanguage.English ? "Save credentials" : "שמור פרטי גישה";
    public static string SyncRegister => Language == AppLanguage.English ? "Register sync account" : "רישום חשבון סנכרון";
    public static string SyncUpload => Language == AppLanguage.English ? "Upload" : "העלה";
    public static string SyncDownload => Language == AppLanguage.English ? "Download" : "הורד";
    public static string SyncNever => Language == AppLanguage.English ? "Never" : "מעולם לא";
    public static string SyncLastUpload(DateTime? when) => Language == AppLanguage.English
        ? $"Last upload: {(when?.ToLocalTime().ToString("g") ?? SyncNever)}"
        : $"העלאה אחרונה: {(when?.ToLocalTime().ToString("g") ?? SyncNever)}";
    public static string SyncLastDownload(DateTime? when) => Language == AppLanguage.English
        ? $"Last download: {(when?.ToLocalTime().ToString("g") ?? SyncNever)}"
        : $"הורדה אחרונה: {(when?.ToLocalTime().ToString("g") ?? SyncNever)}";
    public static string SyncSaved => Language == AppLanguage.English ? "Sync settings saved." : "הגדרות הסנכרון נשמרו.";
    public static string SyncRegistered => Language == AppLanguage.English ? "Sync account registered." : "חשבון הסנכרון נרשם.";
    public static string SyncUploadComplete => Language == AppLanguage.English ? "Snapshot uploaded." : "העותק הועלה.";
    public static string SyncDownloadComplete => Language == AppLanguage.English ? "Snapshot downloaded." : "העותק הורד.";
    public static string SyncFailed(string reason) => Language == AppLanguage.English ? $"Sync failed: {reason}" : $"הסנכרון נכשל: {reason}";
    public static string SyncHttpError(int status) => Language == AppLanguage.English
        ? $"Sync server returned HTTP {AppLayout.FixedText(status)}."
        : $"שרת הסנכרון החזיר HTTP {AppLayout.FixedText(status)}.";
    public static string SyncAccountExists => Language == AppLanguage.English
        ? "That sync username already exists. Save its credentials instead."
        : "שם המשתמש לסנכרון כבר קיים. יש לשמור את פרטי הגישה שלו במקום זאת.";
    public static string SyncHttpsRequired => Language == AppLanguage.English ? "Sync requires an HTTPS URL." : "הסנכרון דורש כתובת HTTPS.";
    public static string SyncCredentialsRequired => Language == AppLanguage.English ? "Save sync credentials first." : "יש לשמור פרטי גישה לסנכרון תחילה.";
    public static string SyncLoginRequired => Language == AppLanguage.English ? "Sign in before uploading." : "יש להיכנס לפני ההעלאה.";
    public static string SyncBothDatabasesRequired => Language == AppLanguage.English ? "Both Specter databases are required." : "נדרשים שני מסדי הנתונים של Specter.";
    public static string SyncBundleTooLarge => Language == AppLanguage.English ? "The sync snapshot exceeds the server size limit." : "עותק הסנכרון גדול ממגבלת הגודל של השרת.";
    public static string SyncInvalidBundle => Language == AppLanguage.English ? "The sync snapshot is incomplete or damaged." : "עותק הסנכרון אינו שלם או פגום.";
    public static string SyncWrongDatabasePassword => Language == AppLanguage.English ? "The Specter login password does not open this snapshot." : "סיסמת הכניסה ל-Specter אינה פותחת את העותק.";
    private const string LanguagePreferenceKey = "app_language";
    private const string ArchiveOutcomeSoldEnglish = "✅ Sold";
    private const string ArchiveOutcomeSoldHebrew = "✅ נמכר";
    private const string ArchiveOutcomeNotSoldEnglish = "❌ Not Sold";
    private const string ArchiveOutcomeNotSoldHebrew = "❌ לא נמכר";
    private const string ArchiveOutcomeNotALeadEnglish = " Not a Lead";
    private const string ArchiveOutcomeNotALeadHebrew = " לא ליד";
    private const string ArchiveOutcomeSoldByAnotherEnglish = " Sold by Another";
    private const string ArchiveOutcomeSoldByAnotherHebrew = " נמכר ע\"י אחר";

    public static AppLanguage Language { get; private set; } = AppLanguage.English;
    private static bool? _privacyMode;
    public static bool PrivacyMode
    {
        get => _privacyMode ??= Microsoft.Maui.Storage.Preferences.Get("privacy_mode", false);
        private set => _privacyMode = value;
    }
    public static event Action? LanguageChanged;
    private static ISharedLanguageStore? _sharedLanguageStore;

    public static void ConfigureLanguageStore(ISharedLanguageStore sharedLanguageStore) =>
        _sharedLanguageStore = sharedLanguageStore;

    public static string ExpireOverdueCalendarLeads => Language == AppLanguage.English
        ? "Move leads to Expired after N days overdue"
        : "העבר לידים לפגי תוקף לאחר N ימי איחור";
    public static string CalendarLeadExpiryOff => Language == AppLanguage.English
        ? "Off"
        : "כבוי";
    public static string CalendarLeadExpiryOn(int days) => Language == AppLanguage.English
        ? $"Days: {AppLayout.FixedText(days)}"
        : $"ימים: {AppLayout.FixedText(days)}";
    public static string AutoArchiveDefaultDays => Language == AppLanguage.English
        ? "Review for auto-archive after N days without a call"
        : "בדיקה לפני ארכוב לאחר N ימים ללא שיחה";
    public static string AutoArchiveNewLeads => Language == AppLanguage.English
        ? "Enable auto-archive review for new leads"
        : "הפעל בדיקת ארכוב ללידים חדשים";
    public static string AutoArchiveIfNotCalled => Language == AppLanguage.English
        ? "Review for auto-archive if not called"
        : "בדוק לפני ארכוב אם לא בוצעה שיחה";
    public static string AutoArchiveDaysOptional => Language == AppLanguage.English
        ? "Days without a call (blank uses Settings default)"
        : "ימים ללא שיחה (ריק משתמש בברירת המחדל שבהגדרות)";
    public static string AutoArchiveDefaultPlaceholder(int days) => Language == AppLanguage.English
        ? $"{AppLayout.FixedText(days)} (default)"
        : $"{AppLayout.FixedText(days)} (ברירת מחדל)";
    public static string AutoArchiveEffectiveDays(int days) => Language == AppLanguage.English
        ? $"Review for auto-archive after {AppLayout.FixedText(days)} days without a call"
        : $"יוצג לבדיקה לפני ארכוב לאחר {AppLayout.FixedText(days)} ימים ללא שיחה";
    public static string AutoArchiveDaysError => Language == AppLanguage.English
        ? "Enter a whole number of days, zero or greater."
        : "יש להזין מספר שלם של ימים, אפס או יותר.";
    public static string ApplyAutoArchiveToAllActive => Language == AppLanguage.English
        ? "Enable review for all active leads"
        : "הפעל בדיקה לכל הלידים הפעילים";
    public static string ApplyAutoArchiveMessage(int total, int due) => Language == AppLanguage.English
        ? $"Enable auto-archive review for {AppLayout.FixedText(total)} active leads? {AppLayout.FixedText(due)} would need review immediately."
        : $"להפעיל בדיקת ארכוב עבור {AppLayout.FixedText(total)} לידים פעילים? {AppLayout.FixedText(due)} ימתינו לבדיקה מיד.";
    public static string AutoArchiveInDays(int days) => Language == AppLanguage.English
        ? $"Auto-archive review in {AppLayout.FixedText(days)} days"
        : $"בדיקת ארכוב בעוד {AppLayout.FixedText(days)} ימים";
    public static string AutoArchiveScheduledAhead => Language == AppLanguage.English
        ? "Scheduled ahead, auto-archive paused" : "מתוזמן לעתיד, בדיקת הארכוב מושהית";
    public static string AutoArchiveWaitingForReview => Language == AppLanguage.English
        ? "Waiting for your review" : "ממתין לבדיקה שלך";
    public static string ReviewAutoArchiveCount(int count) => Language == AppLanguage.English
        ? $"Review auto-archive ({AppLayout.FixedText(count)})"
        : $"בדיקת ארכוב ({AppLayout.FixedText(count)})";
    public static string ReviewAutoArchiveTitle => Language == AppLanguage.English
        ? "Review auto-archive" : "בדיקת ארכוב";
    public static string ReviewAutoArchiveEmpty => Language == AppLanguage.English
        ? "No leads need auto-archive review." : "אין לידים שממתינים לבדיקת ארכוב.";
    public static string KeepSelected => Language == AppLanguage.English
        ? "Keep selected" : "השאר נבחרים";
    public static string ArchiveAll => Language == AppLanguage.English
        ? "Archive all" : "ארכב הכול";
    public static string KeepAll => Language == AppLanguage.English
        ? "Keep all" : "השאר הכול";
    public static string AutoArchiveOutcome => Language == AppLanguage.English
        ? "Auto-archived: no call"
        : "אורכב אוטומטית: ללא שיחה";

    public static string ExpiredBtn => Language == AppLanguage.English
        ? " Expired"
        : " פגי תוקף";
    public static string ExpiredClients => Language == AppLanguage.English
        ? "Expired Leads"
        : "לידים שפג תוקפם";
    public static string ExpiredOn(string date) => Language == AppLanguage.English
        ? $"Expired: {AppLayout.FixedText(date)}"
        : $"פג תוקף: {AppLayout.FixedText(date)}";
    public static string OriginalScheduledDate(string date) => Language == AppLanguage.English
        ? $"Original scheduled date: {AppLayout.FixedText(date)}"
        : $"תאריך מתוכנן מקורי: {AppLayout.FixedText(date)}";
    public static string DaysOverdue(int days) => Language == AppLanguage.English
        ? $"{AppLayout.FixedText(days)} days overdue"
        : $"איחור של {AppLayout.FixedText(days)} ימים";

    public static void Initialize()
    {
        string savedLanguage = Microsoft.Maui.Storage.Preferences.Get(
            LanguagePreferenceKey,
            AppLanguage.English.ToString());
        Language = _sharedLanguageStore?.Read() ??
            (Enum.TryParse(savedLanguage, ignoreCase: true, out AppLanguage language)
            ? language
            : AppLanguage.English);
        Microsoft.Maui.Storage.Preferences.Set(LanguagePreferenceKey, Language.ToString());
    }

    public static void Toggle()
    {
        Language = Language == AppLanguage.English ? AppLanguage.Hebrew : AppLanguage.English;
        Microsoft.Maui.Storage.Preferences.Set(LanguagePreferenceKey, Language.ToString());
        _sharedLanguageStore?.Write(Language);
        LanguageChanged?.Invoke();
    }

    public static void TogglePrivacy()
    {
        PrivacyMode = !PrivacyMode;
        Microsoft.Maui.Storage.Preferences.Set("privacy_mode", PrivacyMode);
        LanguageChanged?.Invoke();
    }

    public static string Mask(string? value) =>
        string.IsNullOrEmpty(value) ? "" : new string('*', Math.Min(value.Length, 8));
    public static string LeadPhoneCopy => Language == AppLanguage.English ? "Copy" : "העתק";
    public static string LeadPhoneCopied => Language == AppLanguage.English ? "Copied" : "הועתק";

    // ── HomePage ──────────────────────────────────────────────────────────
    public static string HomeTitle       => Language == AppLanguage.English ? "Home"              : "בית";
    public static string ToolsTitle => Language == AppLanguage.English ? "SpecterTools" : "כלי Specter";
    public static string ToolsDataLocationHeading => Language == AppLanguage.English ? "Specter data location" : "מיקום הנתונים של Specter";
    public static string ToolsDataLocationRequired => Language == AppLanguage.English
        ? "Choose Specter's LocalState folder containing specter.db and specter_clients.db."
        : "יש לבחור את תיקיית LocalState של Specter שמכילה את specter.db ואת specter_clients.db.";
    public static string ToolsBrowse => Language == AppLanguage.English ? "Choose folder" : "בחירת תיקייה";
    public static string ToolsResetLocation => Language == AppLanguage.English ? "Reset location" : "איפוס מיקום";
    public static string ToolsLocationMissingDatabases => Language == AppLanguage.English
        ? "That folder does not contain both Specter database files."
        : "התיקייה אינה מכילה את שני קובצי מסד הנתונים של Specter.";
    public static string ToolsUsername => Language == AppLanguage.English ? "Username" : "שם משתמש";
    public static string ToolsPassword => Language == AppLanguage.English ? "Password" : "סיסמה";
    public static string ToolsRememberMe => Language == AppLanguage.English ? "Remember me" : "זכור אותי";
    public static string ToolsLogin => Language == AppLanguage.English ? "Login" : "כניסה";
    public static string ToolsLoginFailed => Language == AppLanguage.English
        ? "Login failed. Check the username, password, and data location."
        : "הכניסה נכשלה. יש לבדוק את שם המשתמש, הסיסמה ומיקום הנתונים.";
    public static string ToolsLogout => Language == AppLanguage.English ? "Logout" : "יציאה";
    public static string ToolsQuickCall => Language == AppLanguage.English ? "+1 call attempt" : "+1 ניסיון שיחה";
    public static string ToolsTodayPoints(int points) => Language == AppLanguage.English
        ? $"Today's points: {AppLayout.FixedText(points)}"
        : $"הנקודות היום: {AppLayout.FixedText(points)}";
    public static string ToolsTodayCalls(int calls) => Language == AppLanguage.English
        ? $"Call attempts today: {AppLayout.FixedText(calls)}"
        : $"ניסיונות שיחה היום: {AppLayout.FixedText(calls)}";
    public static string ToolsWorking => Language == AppLanguage.English ? "Working…" : "מבצע…";
    public static string ToolsError(string message) => Language == AppLanguage.English
        ? $"SpecterTools error: {message}"
        : $"שגיאת SpecterTools: {message}";
    public static string SettingsTitle   => Language == AppLanguage.English ? "Settings"          : "הגדרות";
    public static string SettingsButton  => Language == AppLanguage.English ? "Settings"          : "הגדרות";
    public static string LeadsSettingsHeading => Language == AppLanguage.English ? "Leads"        : "לידים";
    public static string ToolbarSettingsHeading => Language == AppLanguage.English ? "Toolbar" : "סרגל כלים";
    public static string ButtonsSettingsHeading => Language == AppLanguage.English ? "Buttons" : "כפתורים";
    public static string DiagnosticsHeading => Language == AppLanguage.English ? "Diagnostics" : "אבחון";
    public static string DiagnosticsCopyLog => Language == AppLanguage.English ? "Copy log" : "העתק יומן";
    public static string DiagnosticsClearLog => Language == AppLanguage.English ? "Clear log" : "נקה יומן";
    public static string DiagnosticsCopied => Language == AppLanguage.English ? "Diagnostic log copied." : "יומן האבחון הועתק.";
    public static string DiagnosticsCopyFailed => Language == AppLanguage.English ? "Could not copy the diagnostic log." : "לא ניתן להעתיק את יומן האבחון.";
    public static string DiagnosticsCleared => Language == AppLanguage.English ? "Diagnostic log cleared." : "יומן האבחון נוקה.";
    public static string DiagnosticsClearFailed => Language == AppLanguage.English ? "Could not clear the diagnostic log." : "לא ניתן לנקות את יומן האבחון.";
    public static string ButtonsSettingsDescription => Language == AppLanguage.English
        ? "Choose which buttons appear in the top toolbar and on the Home page, and their order."
        : "בחרו אילו כפתורים יופיעו בסרגל הכלים העליון ובדף הבית, ובאיזה סדר.";
    public static string HiddenButtonsHeading => Language == AppLanguage.English ? "Hidden" : "מוסתרים";
    public static string CategoriesSettingsHeading => Language == AppLanguage.English ? "Categories" : "קטגוריות";
    public static string NoCategories => Language == AppLanguage.English ? "No categories yet." : "אין עדיין קטגוריות.";
    public static string RenameCategory => Language == AppLanguage.English ? "Rename category" : "שינוי שם קטגוריה";
    public static string DeleteCategoryTitle => Language == AppLanguage.English ? "Delete category" : "מחיקת קטגוריה";
    public static string DeleteCategoryMessage(string name, int leadCount, int objectionCallCount) =>
        Language == AppLanguage.English
            ? $"Delete “{name}”? {leadCount} leads and {objectionCallCount} objection calls will move to None."
            : $"למחוק את „{name}”? {leadCount} לידים ו-{objectionCallCount} שיחות התנגדות יעברו לללא קטגוריה.";
    public static string ShiftChecklistTitle => Language == AppLanguage.English ? "Shift Checklist" : "רשימת משמרת";
    public static string ShiftChecklistButton => Language == AppLanguage.English ? "Shift Checklist" : "רשימת משמרת";
    public static string LogObjectionsButton => Language == AppLanguage.English ? "Log objections" : "תיעוד התנגדויות";
    public static string ObjectionsButton => Language == AppLanguage.English ? "Objections" : "התנגדויות";
    public static string LookoutsButton => Language == AppLanguage.English ? "Lookouts" : "רשימות מעקב";
    public static string LookoutAction => Language == AppLanguage.English ? "Lookout" : "רשימת מעקב";
    public static string LookoutsTitle => Language == AppLanguage.English ? "Lookouts" : "רשימות מעקב";
    public static string AddLookout => Language == AppLanguage.English ? "+ Add lookout" : "+ הוסף רשימת מעקב";
    public static string NewLookout => Language == AppLanguage.English ? "+ New lookout" : "+ רשימת מעקב חדשה";
    public static string NewLookoutTitle => Language == AppLanguage.English ? "New lookout" : "רשימת מעקב חדשה";
    public static string ChooseLookout => Language == AppLanguage.English ? "Choose lookout" : "בחירת רשימת מעקב";
    public static string NoLookouts => Language == AppLanguage.English ? "No lookouts yet." : "אין עדיין רשימות מעקב.";
    public static string LookoutLeadCount(int count) => Language == AppLanguage.English
        ? (count == 1 ? "1 lead" : $"{count} leads")
        : $"{count} לידים";
    public static string LookoutNamePrompt => Language == AppLanguage.English ? "Lookout name" : "שם רשימת המעקב";
    public static string LookoutNamePlaceholder => Language == AppLanguage.English ? "What are you waiting for?" : "למה מחכים?";
    public static string Rename => Language == AppLanguage.English ? "Rename" : "שנה שם";
    public static string RenameLookout => Language == AppLanguage.English ? "Rename lookout" : "שינוי שם רשימת המעקב";
    public static string EditDescription => Language == AppLanguage.English ? "Description" : "תיאור";
    public static string LookoutDescriptionTitle => Language == AppLanguage.English ? "Lookout description" : "תיאור רשימת המעקב";
    public static string LookoutDescriptionPrompt => Language == AppLanguage.English
        ? "What change are you waiting for? (can be empty)"
        : "לאיזה שינוי מחכים? (אפשר להשאיר ריק)";
    public static string LookoutDescriptionPlaceholder => Language == AppLanguage.English
        ? "Describe the change"
        : "תיאור השינוי";
    public static string LookoutNoteTitle => Language == AppLanguage.English ? "Lead note" : "הערה לליד";
    public static string LookoutNotePrompt => Language == AppLanguage.English
        ? "Why does this lead belong here? (optional)"
        : "למה הליד שייך לכאן? (לא חובה)";
    public static string LookoutNotePlaceholder => Language == AppLanguage.English ? "Short note" : "הערה קצרה";
    public static string DeleteLookoutTitle => Language == AppLanguage.English ? "Delete lookout" : "מחיקת רשימת מעקב";
    public static string DeleteLookoutMessage(string name, int count) => Language == AppLanguage.English
        ? $"Delete “{name}”? {count} leads will return to Clients with no scheduled date."
        : $"למחוק את „{name}”? {count} לידים יחזרו ללקוחות ללא תאריך מתוכנן.";
    public static string NoLookoutDescription => Language == AppLanguage.English ? "No description." : "אין תיאור.";
    public static string NoLookoutLeads => Language == AppLanguage.English ? "No leads in this lookout." : "אין לידים ברשימת המעקב הזו.";
    public static string TriggerLookout => Language == AppLanguage.English ? "Triggered: bring all back" : "התרחש: החזר את כולם";
    public static string TriggerLookoutTitle => Language == AppLanguage.English ? "Bring leads back" : "החזרת לידים";
    public static string TriggerLookoutMessage(int count) => Language == AppLanguage.English
        ? $"Bring all {count} leads back with one follow-up date?"
        : $"להחזיר את כל {count} הלידים עם תאריך מעקב אחד?";
    public static string AddLeadsToLookout => Language == AppLanguage.English
        ? "+ Add leads"
        : "+ הוסף לידים";
    public static string AddLeadsToLookoutTitle => Language == AppLanguage.English
        ? "Add leads to lookout"
        : "הוספת לידים לרשימת מעקב";
    public static string SearchLookoutLeadsPlaceholder => Language == AppLanguage.English
        ? "Search name, title, phone, client number or notes"
        : "חיפוש לפי שם, כותרת, טלפון, מספר לקוח או הערות";
    public static string ActiveLeadStatus => Language == AppLanguage.English
        ? "Active"
        : "פעיל";
    public static string ExpiredLeadStatus => Language == AppLanguage.English
        ? "Expired"
        : "פג תוקף";
    public static string LeadInLookout(string name) => Language == AppLanguage.English
        ? $"Lookout: {name}"
        : $"רשימת מעקב: {name}";
    public static string SelectedLeadsNote => Language == AppLanguage.English
        ? "Note for selected leads (optional)"
        : "הערה ללידים שנבחרו (לא חובה)";
    public static string AddSelectedLeads => Language == AppLanguage.English
        ? "Add selected"
        : "הוסף נבחרים";
    public static string NoLeadsAvailableForLookout => Language == AppLanguage.English
        ? "No leads are available to add."
        : "אין לידים זמינים להוספה.";
    public static string NoMatchingLeads => Language == AppLanguage.English
        ? "No matching leads."
        : "לא נמצאו לידים תואמים.";
    public static string Continue => Language == AppLanguage.English ? "Continue" : "המשך";
    public static string LookoutWaitingDays(int days) => Language == AppLanguage.English
        ? (days == 1 ? "Waiting for 1 day" : $"Waiting for {days} days")
        : (days == 1 ? "ממתין יום אחד" : $"ממתין {days} ימים");
    public static string LookoutNote(string note) => Language == AppLanguage.English ? $"Note: {note}" : $"הערה: {note}";
    public static string RemoveFromLookout => Language == AppLanguage.English ? "Remove from lookout" : "הסר מרשימת המעקב";
    public static string MoveToLookout => Language == AppLanguage.English ? "Move to another" : "העבר לרשימה אחרת";
    public static string LogObjectionsTitle => Language == AppLanguage.English ? "Log objections" : "תיעוד התנגדויות";
    public static string ObjectionsTitle => Language == AppLanguage.English ? "Objections" : "התנגדויות";
    public static string LeadType => Language == AppLanguage.English ? "Lead type" : "סוג ליד";
    public static string NewLeadType => Language == AppLanguage.English ? "+ New" : "+ חדש";
    public static string AllLeadTypes => Language == AppLanguage.English ? "All" : "הכול";
    public static string NoLeadType => Language == AppLanguage.English ? "None" : "ללא";
    public static string LinkToLead => Language == AppLanguage.English ? "Link to lead (optional)" : "קישור לליד (לא חובה)";
    public static string SearchLeadsPlaceholder => Language == AppLanguage.English ? "Search saved leads" : "חיפוש לידים שמורים";
    public static string LinkedLead(string name) => Language == AppLanguage.English ? $"Linked: {name}" : $"מקושר: {name}";
    public static string ClearLeadLink => Language == AppLanguage.English ? "Clear link" : "הסר קישור";
    public static string ObjectionSearchPlaceholder => Language == AppLanguage.English ? "Search objections" : "חיפוש התנגדויות";
    public static string TapObjectionToSelect => Language == AppLanguage.English
        ? "Tap a search result to select it."
        : "יש להקיש על תוצאת חיפוש כדי לבחור בה.";
    public static string AddTypedObjection(string text) => Language == AppLanguage.English ? $"Add “{text}”" : $"הוסף „{text}”";
    public static string SelectedObjection(string text) => Language == AppLanguage.English ? $"Selected: {text}" : $"נבחרה: {text}";
    public static string Response => Language == AppLanguage.English ? "Response" : "תגובה";
    public static string ResponseSearchPlaceholder => Language == AppLanguage.English
        ? "Search responses or type a new one"
        : "חיפוש תגובות או הקלדת תגובה חדשה";
    public static string AddTypedResponse(string text) => Language == AppLanguage.English
        ? $"Add “{text}”"
        : $"הוסף „{text}”";
    public static string SelectedResponse(string text) => Language == AppLanguage.English
        ? $"Selected response: {text}"
        : $"תגובה שנבחרה: {text}";
    public static string Outcome => Language == AppLanguage.English ? "Outcome" : "תוצאה";
    public static string Lost => Language == AppLanguage.English ? "Lost" : "אבד";
    public static string Passed => Language == AppLanguage.English ? "Passed" : "עבר";
    public static string Worked => Language == AppLanguage.English ? "Worked" : "עבדה";
    public static string DidntWork => Language == AppLanguage.English ? "Didn't work" : "לא עבדה";
    public static string WordsUsed => Language == AppLanguage.English ? "Words used" : "המילים שבהן השתמשת";
    public static string WordsUsedPlaceholder => Language == AppLanguage.English ? "What did you say? (optional)" : "מה אמרת? (לא חובה)";
    public static string AddObjectionToCall => Language == AppLanguage.English ? "Add to call" : "הוסף לשיחה";
    public static string MissingObjectionLogFields(
        bool objection,
        bool response,
        bool outcome)
    {
        var missing = new List<string>();
        if (objection)
            missing.Add(Language == AppLanguage.English ? "objection" : "התנגדות");
        if (response)
            missing.Add(Language == AppLanguage.English ? "response" : "תגובה");
        if (outcome)
            missing.Add(Language == AppLanguage.English ? "outcome" : "תוצאה");
        return Language == AppLanguage.English
            ? $"Still needed: {string.Join(", ", missing)}"
            : $"עדיין חסר: {string.Join(", ", missing)}";
    }
    public static string PendingObjections => Language == AppLanguage.English ? "This call" : "השיחה הזאת";
    public static string SaveObjectionCall => Language == AppLanguage.English ? "Save call" : "שמור שיחה";
    public static string ObjectionCallSaved => Language == AppLanguage.English ? "Call saved. Ready for the next call." : "השיחה נשמרה. מוכן לשיחה הבאה.";
    public static string PendingObjection(string objection, string response, string outcome) =>
        $"{objection} — {outcome}\n{response}";
    public static string LeadTypeFilter => Language == AppLanguage.English ? "Lead type filter" : "סינון לפי סוג ליד";
    public static string ObjectionCounts(int lost, int passed) => Language == AppLanguage.English
        ? $"Didn't work: {lost}  |  Worked: {passed}"
        : $"לא עבדה: {lost}  |  עבדה: {passed}";
    public static string RenameObjection => Language == AppLanguage.English ? "Rename objection" : "שינוי שם ההתנגדות";
    public static string ObjectionText => Language == AppLanguage.English ? "Objection text" : "טקסט ההתנגדות";
    public static string DeleteObjectionTitle => Language == AppLanguage.English ? "Delete objection" : "מחיקת התנגדות";
    public static string DeleteObjectionMessage(string text, int eventCount) => Language == AppLanguage.English
        ? $"Delete “{text}”? {eventCount} recorded events will also be removed."
        : $"למחוק את „{text}”? גם {eventCount} אירועים מתועדים יימחקו.";
    public static string ObjectionDetailsTitle(string text) => Language == AppLanguage.English ? $"Objection: {text}" : $"התנגדות: {text}";
    public static string PassedResponses => Language == AppLanguage.English ? "Passed responses" : "תגובות שעברו את ההתנגדות";
    public static string NoPassedResponses => Language == AppLanguage.English ? "No passed responses yet." : "אין עדיין תגובות שעברו את ההתנגדות.";
    public static string NoWordsRecorded => Language == AppLanguage.English ? "No words recorded" : "לא תועדו מילים";
    public static string ResponseEffectiveness => Language == AppLanguage.English
        ? "Response effectiveness"
        : "יעילות תגובות";
    public static string NoResponsesRecorded => Language == AppLanguage.English
        ? "No response uses recorded yet."
        : "עדיין לא תועד שימוש בתגובות.";
    public static string NoResponse => Language == AppLanguage.English ? "No response" : "ללא תגובה";
    public static string ResponseEffectivenessCounts(int worked, int didntWork, double workedRate) =>
        Language == AppLanguage.English
            ? $"Worked: {AppLayout.FixedText(worked)}  |  Didn't work: {AppLayout.FixedText(didntWork)}  |  {AppLayout.FixedText(workedRate.ToString("P0"))} worked"
            : $"עבדה: {AppLayout.FixedText(worked)}  |  לא עבדה: {AppLayout.FixedText(didntWork)}  |  {AppLayout.FixedText(workedRate.ToString("P0"))} הצלחה";
    public static string LowData => Language == AppLanguage.English ? "Low data (fewer than 3 uses)" : "מעט נתונים (פחות מ-3 שימושים)";
    public static string RenameResponse => Language == AppLanguage.English ? "Rename response" : "שינוי שם התגובה";
    public static string ResponseText => Language == AppLanguage.English ? "Response text" : "טקסט התגובה";
    public static string DeleteResponseTitle => Language == AppLanguage.English ? "Delete response" : "מחיקת תגובה";
    public static string DeleteResponseMessage(string text, int eventCount) => Language == AppLanguage.English
        ? $"Delete “{text}”? It will be unlinked from {eventCount} events. The events will be kept."
        : $"למחוק את „{text}”? הקישור יוסר מ-{eventCount} אירועים. האירועים יישמרו.";
    public static string Merge => Language == AppLanguage.English ? "Merge" : "מיזוג";
    public static string MergeResponse => Language == AppLanguage.English ? "Merge response" : "מיזוג תגובה";
    public static string NoMergeTargets => Language == AppLanguage.English
        ? "There is no other response for this objection to merge into."
        : "אין תגובה אחרת להתנגדות זו שאפשר למזג אליה.";
    public static string MergeResponseMessage(string source, string target) => Language == AppLanguage.English
        ? $"Merge “{source}” into “{target}”? All uses will move to the target response."
        : $"למזג את „{source}” לתוך „{target}”? כל השימושים יעברו לתגובת היעד.";
    public static string ResponseHistoryTitle(string response) => Language == AppLanguage.English
        ? $"Response: {response}"
        : $"תגובה: {response}";
    public static string NoResponseHistory => Language == AppLanguage.English
        ? "No history for this response."
        : "אין היסטוריה לתגובה זו.";
    public static string CountsByLeadType => Language == AppLanguage.English ? "Counts by lead type" : "ספירות לפי סוג ליד";
    public static string ObjectionDetailDate(string date) => Language == AppLanguage.English
        ? $"Date: {AppLayout.FixedText(date)}"
        : $"תאריך: {AppLayout.FixedText(date)}";
    public static string ObjectionDetailLead(string name) => Language == AppLanguage.English ? $"Lead: {name}" : $"ליד: {name}";
    public static string NoObjectionsFound => Language == AppLanguage.English ? "No objections found." : "לא נמצאו התנגדויות.";
    public static string StartOfShift => Language == AppLanguage.English ? "Start of shift" : "תחילת משמרת";
    public static string EndOfShift => Language == AppLanguage.English ? "End of shift" : "סוף משמרת";
    public static string ChecklistAddPlaceholder => Language == AppLanguage.English ? "Add an item" : "הוסף פריט";
    public static string Edit => Language == AppLanguage.English ? "Edit" : "ערוך";
    public static string EditChecklistItem => Language == AppLanguage.English ? "Edit checklist item" : "עריכת פריט ברשימה";
    public static string ChecklistItemText => Language == AppLanguage.English ? "Item text" : "טקסט הפריט";
    public static string MoveUp => "↑";
    public static string MoveDown => "↓";
    public static string ChecklistProgress(int done, int total) => Language == AppLanguage.English
        ? $"{done} / {total} done"
        : $"{done} / {total} הושלמו";
    public static string ChecklistStreak(int days) => Language == AppLanguage.English
        ? (days == 1 ? "1 day in a row" : $"{days} days in a row")
        : (days == 1 ? "יום אחד ברצף" : $"{days} ימים ברצף");
    public static string ChecklistProgressWithStreak(int done, int total, int streak) =>
        total == 0
            ? ChecklistProgress(done, total)
            : $"{ChecklistProgress(done, total)}  •  {ChecklistStreak(streak)}";
    public static string ChecklistSectionButton(
        string section,
        int done,
        int total,
        int streak) => total == 0
            ? $"{section}\n{done} / {total}"
            : $"{section}\n{done} / {total}  •  {ChecklistStreak(streak)}";
    public static string ChecklistItemOptions => Language == AppLanguage.English ? "Item options" : "אפשרויות פריט";
    public static string EditText => Language == AppLanguage.English ? "Edit text" : "עריכת טקסט";
    public static string Colors => Language == AppLanguage.English ? "Colors" : "צבעים";
    public static string ColorOptions => Language == AppLanguage.English ? "Color options" : "אפשרויות צבע";
    public static string UseStylePreset => Language == AppLanguage.English ? "Use a preset" : "שימוש בסגנון שמור";
    public static string ResetToDefault => Language == AppLanguage.English ? "Reset to default" : "חזרה לברירת המחדל";
    public static string ChooseStylePreset => Language == AppLanguage.English ? "Choose style preset" : "בחירת סגנון שמור";
    public static string CustomColors => Language == AppLanguage.English ? "Custom colors" : "צבעים מותאמים";
    public static string ClearStyle => Language == AppLanguage.English ? "Use default look" : "שימוש במראה הרגיל";
    public static string StylePresetsHeading => Language == AppLanguage.English ? "Style presets" : "סגנונות שמורים";
    public static string AddStylePreset => Language == AppLanguage.English ? "Add preset" : "הוספת סגנון";
    public static string EditStylePreset => Language == AppLanguage.English ? "Edit preset" : "עריכת סגנון";
    public static string PresetName => Language == AppLanguage.English ? "Preset name" : "שם הסגנון";
    public static string FillColor => Language == AppLanguage.English ? "Fill color" : "צבע רקע";
    public static string FontColor => Language == AppLanguage.English ? "Font color" : "צבע טקסט";
    public static string HexColorPlaceholder => Language == AppLanguage.English ? "Hex color, e.g. #2A2A3E" : "צבע hex, לדוגמה #2A2A3E";
    public static string ColorSelectionTitle => Language == AppLanguage.English ? "Choose colors" : "בחירת צבעים";
    public static string ColorPreview => Language == AppLanguage.English ? "Preview" : "תצוגה מקדימה";
    public static string InvalidHexColorTitle => Language == AppLanguage.English ? "Invalid color" : "צבע לא תקין";
    public static string InvalidHexColorMessage => Language == AppLanguage.English
        ? "Enter valid hex colors for both fill and font."
        : "יש להזין צבעי hex תקינים לרקע ולטקסט.";
    public static string SaveAsPreset => Language == AppLanguage.English ? "Save as preset" : "שמירה כסגנון";
    public static string NoStylePresets => Language == AppLanguage.English ? "No style presets yet." : "אין עדיין סגנונות שמורים.";
    public static string DeleteStylePresetTitle => Language == AppLanguage.English ? "Delete preset" : "מחיקת סגנון";
    public static string DeleteStylePresetMessage(string name, int usageCount) => Language == AppLanguage.English
        ? $"Delete {name}? {usageCount} checklist items or hub buttons use it and will return to the default look."
        : $"למחוק את {name}? {usageCount} פריטי רשימה או כפתורי משמרת משתמשים בו ויחזרו למראה הרגיל.";
    public static string Welcome(string user) => Language == AppLanguage.English
        ? $"Welcome, {user}" : $"ברוך הבא, {user}";
    public static string PointsTitle => Language == AppLanguage.English ? "Points" : "נקודות";
    public static string PointsToolbarLabel => PointsTitle;
    public static string QuickCallAction => Language == AppLanguage.English ? "+1 Call" : "+1 שיחה";
    public static string TodaysPoints(int points) => Language == AppLanguage.English
        ? $"Today's points: {AppLayout.FixedText(points)}"
        : $"הנקודות היום: {AppLayout.FixedText(points)}";
    public static string YesterdaysPoints(int points) => Language == AppLanguage.English
        ? $"Yesterday: {AppLayout.FixedText(points)}"
        : $"אתמול: {AppLayout.FixedText(points)}";
    public static string MonthPointsAverage(double average) => Language == AppLanguage.English
        ? $"This month's daily average: {AppLayout.FixedText(average.ToString("0.0"))}"
        : $"ממוצע יומי החודש: {AppLayout.FixedText(average.ToString("0.0"))}";
    public static string OpenPoints => Language == AppLanguage.English ? "Open points" : "פתח נקודות";
    public static string PointHistory => Language == AppLanguage.English ? "Point history" : "היסטוריית נקודות";
    public static string PointRangeThirtyDays => Language == AppLanguage.English ? "30 days" : "30 ימים";
    public static string PointRangeNinetyDays => Language == AppLanguage.English ? "90 days" : "90 ימים";
    public static string PointRangeTwelveMonths => Language == AppLanguage.English ? "12 months" : "12 חודשים";
    public static string MonthlyPointAverages => Language == AppLanguage.English ? "Monthly averages" : "ממוצעים חודשיים";
    public static string Month => Language == AppLanguage.English ? "Month" : "חודש";
    public static string TotalPoints => Language == AppLanguage.English ? "Total" : "סך הכול";
    public static string ActiveDays => Language == AppLanguage.English ? "Active days" : "ימים פעילים";
    public static string AverageActiveDay => Language == AppLanguage.English ? "Avg / active day" : "ממוצע ליום פעיל";
    public static string AverageCalendarDay => Language == AppLanguage.English ? "Avg / calendar day" : "ממוצע ליום קלנדרי";
    public static string NoPointHistory => Language == AppLanguage.English ? "No point history yet." : "אין עדיין היסטוריית נקודות.";
    public static string ScoringVersions => Language == AppLanguage.English ? "Scoring" : "ניקוד";
    public static string NewScoringVersion => Language == AppLanguage.English ? "New version" : "גרסה חדשה";
    public static string CallAttemptPointsPrompt => Language == AppLanguage.English ? "Points per call attempt" : "נקודות לכל ניסיון שיחה";
    public static string ScoringNotePrompt => Language == AppLanguage.English ? "Version note" : "הערה לגרסה";
    public static string PointsMustBeNumber => Language == AppLanguage.English ? "Points must be a whole number." : "הנקודות חייבות להיות מספר שלם.";
    public static string DefaultScoringVersion => Language == AppLanguage.English ? "Default scoring" : "ניקוד ברירת מחדל";
    public static string ScoringVersionTitle(int version, bool active) => Language == AppLanguage.English
        ? $"Version {AppLayout.FixedText(version)}{(active ? " — Active" : "")}"
        : $"גרסה {AppLayout.FixedText(version)}{(active ? " — פעילה" : "")}";
    public static string ScoringVersionDate(DateTime date) => Language == AppLanguage.English
        ? $"Created: {AppLayout.FixedText(date.ToString("g"))}"
        : $"נוצרה: {AppLayout.FixedText(date.ToString("g"))}";
    public static string ScoringRule(string actionCode, int points) => actionCode switch
    {
        PointActionCodes.CallAttempt => Language == AppLanguage.English
            ? $"Call attempt: {AppLayout.FixedText(points)} points"
            : $"ניסיון שיחה: {AppLayout.FixedText(points)} נקודות",
        _ => $"{actionCode}: {AppLayout.FixedText(points)}"
    };
    public static string RevertScoringVersion => Language == AppLanguage.English ? "Revert to this version" : "חזור לגרסה הזאת";
    public static string Revert => Language == AppLanguage.English ? "Revert" : "חזור";
    public static string ConfirmScoringRevert(int version) => Language == AppLanguage.English
        ? $"Create a new active version using the rules from version {AppLayout.FixedText(version)}?"
        : $"ליצור גרסה פעילה חדשה עם הכללים של גרסה {AppLayout.FixedText(version)}?";
    public static string ScoringRevertedFrom(int version) => Language == AppLanguage.English
        ? $"Reverted from version {AppLayout.FixedText(version)}"
        : $"חזרה מגרסה {AppLayout.FixedText(version)}";
    public static string RecalculatePointHistory => Language == AppLanguage.English ? "Recalculate history" : "חשב מחדש את ההיסטוריה";
    public static string Recalculate => Language == AppLanguage.English ? "Recalculate" : "חשב מחדש";
    public static string ConfirmPointRecalculation(int version, int before, int after) => Language == AppLanguage.English
        ? $"Re-score all past events with version {AppLayout.FixedText(version)}? Total changes from {AppLayout.FixedText(before)} to {AppLayout.FixedText(after)}."
        : $"לחשב מחדש את כל האירועים לפי גרסה {AppLayout.FixedText(version)}? הסך ישתנה מ-{AppLayout.FixedText(before)} ל-{AppLayout.FixedText(after)}.";
    public static string TodaysQueue => Language == AppLanguage.English ? "Today's queue" : "התור של היום";
    public static string QueueToolbarLabel => Language == AppLanguage.English ? "Queue" : "תור";
    public static string NothingDueToday => Language == AppLanguage.English ? "Nothing due today." : "אין משימות להיום.";
    public static string LogCall => Language == AppLanguage.English ? "Log call" : "רישום שיחה";
    public static string ClosingChancePercent(int chance) => Language == AppLanguage.English
        ? $"Closing chance: {AppLayout.FixedText($"{chance}%")}"
        : $"סיכוי סגירה: {AppLayout.FixedText($"{chance}%")}";
    public static string DaysSinceLastCall(int? days) => Language == AppLanguage.English
        ? days.HasValue
            ? (days.Value == 0 ? "Last call: today" : $"Last call: {AppLayout.FixedText(days.Value)} days ago")
            : "Never called"
        : days.HasValue
            ? (days.Value == 0 ? "שיחה אחרונה: היום" : $"שיחה אחרונה: לפני {AppLayout.FixedText(days.Value)} ימים")
            : "לא בוצעה שיחה";
    public static string QueueClosingChance(int chance) =>
        AppLayout.FixedText($"{chance}%");
    public static string QueueDaysOverdue(int days) => Language == AppLanguage.English
        ? $"{AppLayout.FixedText($"{days}d")} overdue"
        : $"באיחור {AppLayout.FixedText(days)} ימים";
    public static string QueueLastCallAge(int? days) => Language == AppLanguage.English
        ? days.HasValue
            ? (days.Value == 0 ? "Called today" : $"{AppLayout.FixedText($"{days.Value}d")} since call")
            : "Never called"
        : days.HasValue
            ? (days.Value == 0 ? "שיחה היום" : $"{AppLayout.FixedText(days.Value)} ימים משיחה")
            : "טרם בוצעה שיחה";
    public static string LeadCardCallAge(int? days) => Language == AppLanguage.English
        ? (days.HasValue
            ? (days.Value == 0 ? "Called today" : $"{AppLayout.FixedText(days.Value)} days since call")
            : "Never called")
        : (days.HasValue
            ? (days.Value == 0 ? "בוצעה שיחה היום" : $"{AppLayout.FixedText(days.Value)} ימים מאז השיחה")
            : "טרם בוצעה שיחה");
    public static string LeadCardAddedAge(int days) => Language == AppLanguage.English
        ? (days == 0 ? "Added today" : $"Added {AppLayout.FixedText(days)} days ago")
        : (days == 0 ? "נוסף היום" : $"נוסף לפני {AppLayout.FixedText(days)} ימים");
    public static string LeadCardAges(int? daysSinceCall, int daysSinceAdded) =>
        $"{LeadCardCallAge(daysSinceCall)} · {LeadCardAddedAge(daysSinceAdded)}";
    public static string LeadAgingBucketTitle(LeadAgingBucket bucket) => bucket switch
    {
        LeadAgingBucket.Today => Today,
        LeadAgingBucket.OneDay => OneDay,
        LeadAgingBucket.TwoToThreeDays => TwoToThreeDays,
        LeadAgingBucket.FourToSixDays => FourToSixDays,
        _ => SevenDaysPlus
    };
    public static string Logout          => Language == AppLanguage.English ? "Logout"            : "התנתק";
    public static string ClientsBtn      => Language == AppLanguage.English ? "＋ Clients"        : "＋ לקוחות";
    public static string CalendarBtn     => Language == AppLanguage.English ? " Calendar"         : " לוח שנה";
    public static string ArchivedBtn     => Language == AppLanguage.English ? " Archived"         : " ארכיון";
    public static string ToggleLang      => Language == AppLanguage.English ? " עברית"          : " English";
    public static string PrivacyOn       => Language == AppLanguage.English ? " Privacy ON"       : " פרטיות פועל";
    public static string PrivacyOff      => Language == AppLanguage.English ? " Privacy OFF"      : " פרטיות כבוי";
    public static string ToolbarChecklist => Language == AppLanguage.English ? "Checklist" : "רשימה";
    public static string ToolbarPrivacyOn => Language == AppLanguage.English ? "Privacy ON" : "פרטיות פעילה";
    public static string ToolbarPrivacyOff => Language == AppLanguage.English ? "Privacy OFF" : "פרטיות כבויה";
    public static string ToolbarDestination(string code) => code switch
    {
        AppToolbarConfiguration.HomeCode => HomeTitle,
        AppToolbarConfiguration.LanguageCode => ToggleLang,
        AppToolbarConfiguration.LogoutCode => Logout,
        AppToolbarConfiguration.AutoArchiveReviewCode => Language == AppLanguage.English ? "Review auto-archive" : "בדיקת ארכוב אוטומטי",
        AppToolbarConfiguration.ClientsCode => ClientsTitle,
        AppToolbarConfiguration.CalendarCode => CalendarTitle,
        AppToolbarConfiguration.QueueCode => QueueToolbarLabel,
        AppToolbarConfiguration.MustCallCode => MustCallTitle,
        AppToolbarConfiguration.PointsCode => PointsToolbarLabel,
        AppToolbarConfiguration.QuickCallCode => QuickCallAction,
        AppToolbarConfiguration.LogObjectionsCode => LogObjectionsButton,
        AppToolbarConfiguration.ObjectionsCode => ObjectionsButton,
        AppToolbarConfiguration.ShiftChecklistCode => ToolbarChecklist,
        AppToolbarConfiguration.ExpiredCode => ExpiredClients,
        AppToolbarConfiguration.ArchivedCode => ArchivedClients,
        AppToolbarConfiguration.LookoutsCode => LookoutsButton,
        AppToolbarConfiguration.StatsCode => StatsTitle,
        AppToolbarConfiguration.CallsCode => CallsTitle,
        AppToolbarConfiguration.SalesCode => SalesTitle,
        AppToolbarConfiguration.SalesGameCode => SalesGameTitle,
        AppToolbarConfiguration.SettingsCode => SettingsButton,
        AppToolbarConfiguration.SyncCode => SyncTitle,
        AppToolbarConfiguration.UploadCode => SyncUpload,
        AppToolbarConfiguration.DownloadCode => SyncDownload,
        AppToolbarConfiguration.CommandsCode => CommandsTitle,
        AppToolbarConfiguration.PrivacyCode => Language == AppLanguage.English ? "Privacy" : "פרטיות",
        _ => code
    };

    public static string HomeDestination(string code) => code switch
    {
        AppToolbarConfiguration.ClientsCode => ClientsBtn,
        AppToolbarConfiguration.CalendarCode => CalendarBtn,
        AppToolbarConfiguration.ArchivedCode => ArchivedBtn,
        AppToolbarConfiguration.ExpiredCode => ExpiredBtn,
        AppToolbarConfiguration.ShiftChecklistCode => ShiftChecklistButton,
        AppToolbarConfiguration.PrivacyCode => PrivacyMode ? PrivacyOn : PrivacyOff,
        _ => ToolbarDestination(code)
    };
    public static string ShowInToolbar => Language == AppLanguage.English ? "Show in toolbar" : "הצגה בסרגל הכלים";
    public static string ShowOnHome => Language == AppLanguage.English ? "Show on Home" : "הצגה בדף הבית";
    public static string ToolbarOrder => Language == AppLanguage.English ? "Toolbar order" : "סדר בסרגל הכלים";
    public static string HomeOrder => Language == AppLanguage.English ? "Home order" : "סדר בדף הבית";
    public static string HomeSortLabel => Language == AppLanguage.English ? "Sort" : "מיון";
    public static string HomeSortManual => Language == AppLanguage.English ? "Manual" : "ידני";
    public static string HomeSortAz => Language == AppLanguage.English ? "A → Z" : "א → ת";
    public static string HomeSortZa => Language == AppLanguage.English ? "Z → A" : "ת → א";
    public static string HomeSortName(string mode) => mode switch
    {
        HomeSortModes.Az => HomeSortAz,
        HomeSortModes.Za => HomeSortZa,
        _ => HomeSortManual
    };
    public static string QuickAccessTitle => Language == AppLanguage.English
        ? "Quick Access" : "גישה מהירה";
    public static string PinToQuickAccess => Language == AppLanguage.English
        ? "Pin to Quick Access" : "הצמדה לגישה מהירה";
    public static string UnpinFromQuickAccess => Language == AppLanguage.English
        ? "Unpin from Quick Access" : "הסרה מגישה מהירה";
    public static string HomeQuickAccessMenu => "⋮";
    public static string HomePinnedStar => "★";
    public static string HomeUnpinnedStar => "☆";
    public static string HomePinRequiresVisible => Language == AppLanguage.English
        ? "Show this button on Home before pinning it." : "יש להציג את הכפתור בדף הבית לפני שמצמידים אותו.";
    public static string CommandHomePinChange(string name, bool pinned) => Language == AppLanguage.English
        ? $"{(pinned ? "Pin" : "Unpin")} Home button {name}"
        : $"{(pinned ? "הצמדת" : "הסרת")} כפתור דף הבית {name}";
    public static string HomeEnglishRange(int index) => new[]
        { "A–E", "F–J", "K–O", "P–T", "U–Z" }[index];
    public static string HomeHebrewRange(int index) => new[]
        { "א–ה", "ו–י", "כ–ס", "ע–ת" }[index];
    public static string HomeOtherRange => "#";
    public static string KeepSettingsReachable => Language == AppLanguage.English ? "Settings must remain visible on Home or in the toolbar." : "ההגדרות חייבות להישאר גלויות בדף הבית או בסרגל הכלים.";
    public static string KeepLogoutReachable => Language == AppLanguage.English ? "Logout must remain visible on Home or in the toolbar." : "ההתנתקות חייבת להישאר גלויה בדף הבית או בסרגל הכלים.";
    public static string StatsTitle      => Language == AppLanguage.English ? "Stats"             : "סטטיסטיקות";
    public static string CallsTitle => Language == AppLanguage.English ? "Calls" : "שיחות";
    public static string CallsSelectedDay(bool today) => Language == AppLanguage.English
        ? today ? "Calls today" : "Calls on selected day"
        : today ? "שיחות היום" : "שיחות ביום שנבחר";
    public static string CallsPreviousDay => AppLayout.PreviousSymbol;
    public static string CallsNextDay => AppLayout.NextSymbol;
    public static string CallsDayBreakdown => Language == AppLanguage.English
        ? "Calls by category" : "שיחות לפי קטגוריה";
    public static string CallsRecentDays => Language == AppLanguage.English
        ? "Last 14 days" : "14 הימים האחרונים";
    public static string CallsCategoryBreakdown => Language == AppLanguage.English
        ? "Category breakdown" : "פירוט לפי קטגוריה";
    public static string CallsThisWeek => Language == AppLanguage.English ? "This week" : "השבוע";
    public static string CallsThisMonth => Language == AppLanguage.English ? "This month" : "החודש";
    public static string CallsLastThirtyDays => Language == AppLanguage.English
        ? "Last 30 days" : "30 הימים האחרונים";
    public static string CallsAllTime => Language == AppLanguage.English ? "All time" : "כל הזמן";
    public static string CallsUnassigned => Language == AppLanguage.English ? "Unassigned" : "לא משויך";
    public static string CallsNoDayCalls => Language == AppLanguage.English
        ? "No calls on this day" : "אין שיחות ביום הזה";
    public static string CallsNoPeriodData => Language == AppLanguage.English
        ? "No calls or decided outcomes in this period" : "אין שיחות או תוצאות שהוכרעו בתקופה הזאת";
    public static string CallsNoRate => "—";
    public static string CallsPercent(double value) => AppLayout.FixedText($"{value:0}%");
    public static string CallsDecimal(double value) => AppLayout.FixedText($"{value:0.#}");
    public static string CallsDayCategory(string category, int count, int percent) =>
        $"{category} · {AppLayout.FixedText(count)} · {AppLayout.FixedText($"{percent}%")}";
    public static string CallsTrendDay(DateTime day, int count) =>
        Language == AppLanguage.English
            ? $"{AppLayout.FixedText(day.ToString("dd/MM"))} · {AppLayout.FixedText(count)} calls"
            : $"{AppLayout.FixedText(day.ToString("dd/MM"))} · {AppLayout.FixedText(count)} שיחות";
    public static string CallsPeriodMetrics(int calls, int sold, string closing,
        int decided, string perHundred) => Language == AppLanguage.English
            ? $"Calls {AppLayout.FixedText(calls)} · Sold {AppLayout.FixedText(sold)} · Closing {closing} ({AppLayout.FixedText(sold)}/{AppLayout.FixedText(decided)}) · Sales per 100 calls {perHundred}"
            : $"שיחות {AppLayout.FixedText(calls)} · נמכרו {AppLayout.FixedText(sold)} · אחוז סגירה {closing} ({AppLayout.FixedText(sold)}/{AppLayout.FixedText(decided)}) · מכירות ל־100 שיחות {perHundred}";
    public static string CallsAttributionNote => Language == AppLanguage.English
        ? "New linked calls use the lead's category at call time; older calls use its current category when available. Calls without a lead are Unassigned. Archive outcomes use the lead's current category."
        : "שיחות חדשות שמקושרות לליד משתמשות בקטגוריה בזמן השיחה; שיחות ישנות משתמשות בקטגוריה הנוכחית. שיחות ללא ליד אינן משויכות. תוצאות ארכיון משתמשות בקטגוריה הנוכחית של הליד.";
    public static string Today           => Language == AppLanguage.English ? "Today"             : "היום";
    public static string OneDay          => AppLayout.FixedText(Language == AppLanguage.English ? "1d" : "1י");
    public static string TwoToThreeDays  => AppLayout.FixedText(Language == AppLanguage.English ? "2-3d" : "2-3י");
    public static string FourToSixDays  => AppLayout.FixedText(Language == AppLanguage.English ? "4-6d" : "4-6י");
    public static string SevenDaysPlus  => AppLayout.FixedText(Language == AppLanguage.English ? "7d+" : "7י+");

    // ── LoginPage ─────────────────────────────────────────────────────────
    public static string Login           => Language == AppLanguage.English ? "Login"             : "כניסה";
    public static string Username        => Language == AppLanguage.English ? "Username"          : "שם משתמש";
    public static string Password        => Language == AppLanguage.English ? "Password"          : "סיסמה";
    public static string Register        => Language == AppLanguage.English ? "Register"          : "הרשמה";
    public static string RememberMe      => Language == AppLanguage.English ? "Remember me"       : "זכור אותי";
    public static string CreateTestUser  => Language == AppLanguage.English ? "⚡ Dev: Create Test User" : "⚡ פיתוח: צור משתמש בדיקה";
    public static string OpenDataFolder  => Language == AppLanguage.English ? "Open Data Folder"  : "פתח תיקיית נתונים";
    public static string ManualBackup    => Language == AppLanguage.English ? "Manual Backup"     : "גיבוי ידני";
    public static string BackupComplete  => Language == AppLanguage.English ? "Backup Complete"   : "הגיבוי הושלם";
    public static string BackupFailed    => Language == AppLanguage.English ? "Backup Failed"     : "הגיבוי נכשל";
    public static string InvalidLogin    => Language == AppLanguage.English
        ? "Invalid username or password." : "שם המשתמש או הסיסמה שגויים.";
    public static string DatabaseError(string exceptionMessage) => Language == AppLanguage.English
        ? $"Database error: {exceptionMessage}"
        : $"שגיאת מסד נתונים: {exceptionMessage}";
    public static string AccountDatabaseNotFound => Language == AppLanguage.English
        ? "The account database was not found."
        : "מסד הנתונים של החשבון לא נמצא.";
    public static string OperationalDatabaseNotFound => Language == AppLanguage.English
        ? "The operational database was not found."
        : "מסד הנתונים התפעולי לא נמצא.";
    public static string RegistrationLoginFailed => Language == AppLanguage.English
        ? "Registration succeeded, but login failed." : "ההרשמה הצליחה, אך הכניסה נכשלה.";
    public static string SessionRestoreFailed(string exceptionMessage) => Language == AppLanguage.English
        ? $"Could not restore the saved session: {exceptionMessage}"
        : $"לא ניתן לשחזר את ההפעלה השמורה: {exceptionMessage}";
    public static string DevRegisterFailed(string error) => Language == AppLanguage.English
        ? $"DEV register failed: {error}" : $"הרשמת הפיתוח נכשלה: {error}";
    public static string DevLoginFailed => Language == AppLanguage.English
        ? "DEV login failed after register" : "כניסת הפיתוח נכשלה לאחר ההרשמה";

    // ── ClientsPage ───────────────────────────────────────────────────────
    public static string ClientsTitle    => Language == AppLanguage.English ? "Clients"           : "לקוחות";
    public static string ListView => Language == AppLanguage.English ? "List" : "רשימה";
    public static string BoardView => Language == AppLanguage.English ? "Board" : "לוח";
    public static string GroupBy => Language == AppLanguage.English ? "Group by" : "קיבוץ לפי";
    public static string GroupByScheduledDate => Language == AppLanguage.English ? "Scheduled date" : "תאריך מתוכנן";
    public static string GroupByLastCalled => Language == AppLanguage.English ? "Last called" : "שיחה אחרונה";
    public static string GroupByClosingChance => Language == AppLanguage.English ? "Closing chance" : "סיכוי סגירה";
    public static string GroupByCategory => Language == AppLanguage.English ? "Category" : "קטגוריה";
    public static string Overdue => Language == AppLanguage.English ? "Overdue" : "באיחור";
    public static string NoDate => Language == AppLanguage.English ? "No date" : "ללא תאריך";
    public static string NoCategory => Language == AppLanguage.English ? "No category" : "ללא קטגוריה";
    public static string Never => Language == AppLanguage.English ? "Never" : "מעולם לא";
    public static string LastCalledToday => Language == AppLanguage.English ? "Today" : "היום";
    public static string LastCalledOneDayAgo => Language == AppLanguage.English ? "1 day ago" : "לפני יום";
    public static string LastCalledTwoToThreeDaysAgo => Language == AppLanguage.English ? "2-3 days ago" : "לפני 2-3 ימים";
    public static string LastCalledFourToSixDaysAgo => Language == AppLanguage.English ? "4-6 days ago" : "לפני 4-6 ימים";
    public static string LastCalledSevenPlusDaysAgo => Language == AppLanguage.English ? "7+ days ago" : "לפני 7+ ימים";
    public static string ClosingChance75To100 => AppLayout.FixedText("75-100%");
    public static string ClosingChance50To74 => AppLayout.FixedText("50-74%");
    public static string ClosingChance25To49 => AppLayout.FixedText("25-49%");
    public static string ClosingChance0To24 => AppLayout.FixedText("0-24%");
    public static string BoardColumnHeader(string name, int count) =>
        $"{name} ({AppLayout.FixedText(count)})";
    public static string BoardLeadDetails(int chance, string scheduledDate)
    {
        string dateText = scheduledDate == NoDate
            ? scheduledDate
            : AppLayout.FixedText(scheduledDate);
        return Language == AppLanguage.English
            ? $"{AppLayout.FixedText($"{chance}%")} · Scheduled: {dateText}"
            : $"{AppLayout.FixedText($"{chance}%")} · מתוכנן: {dateText}";
    }
    public static string SearchPlaceholder => Language == AppLanguage.English ? "Search..."       : "חפש...";
    public static string AddBtn          => Language == AppLanguage.English ? "＋ Add"            : "＋ הוסף";
    public static string NoClients       => Language == AppLanguage.English ? "No clients yet."   : "אין לקוחות עדיין.";
    public static string Archive         => Language == AppLanguage.English ? "Archive"           : "ארכיון";
    public static string ArchiveOutcomeSold      => Language == AppLanguage.English ? ArchiveOutcomeSoldEnglish : ArchiveOutcomeSoldHebrew;
    public static string ArchiveOutcomeNotSold   => Language == AppLanguage.English ? ArchiveOutcomeNotSoldEnglish : ArchiveOutcomeNotSoldHebrew;
    public static string ArchiveOutcomeNotALead  => Language == AppLanguage.English ? ArchiveOutcomeNotALeadEnglish : ArchiveOutcomeNotALeadHebrew;
    public static string ArchiveOutcomeSoldByAnother =>
        Language == AppLanguage.English ? ArchiveOutcomeSoldByAnotherEnglish : ArchiveOutcomeSoldByAnotherHebrew;
    public static string ArchiveOutcomeUnknown => Language == AppLanguage.English
        ? "Unknown archive outcome" : "תוצאת ארכוב לא ידועה";
    public static string NormalizeArchiveOutcome(string? outcome) => outcome switch
    {
        ArchiveOutcomeSoldEnglish or ArchiveOutcomeSoldHebrew or ArchiveOutcomeValues.Sold =>
            ArchiveOutcomeValues.Sold,
        ArchiveOutcomeNotSoldEnglish or ArchiveOutcomeNotSoldHebrew or ArchiveOutcomeValues.NotSold =>
            ArchiveOutcomeValues.NotSold,
        ArchiveOutcomeNotALeadEnglish or ArchiveOutcomeNotALeadHebrew or ArchiveOutcomeValues.NotALead =>
            ArchiveOutcomeValues.NotALead,
        ArchiveOutcomeSoldByAnotherEnglish or ArchiveOutcomeSoldByAnotherHebrew or ArchiveOutcomeValues.SoldByAnother =>
            ArchiveOutcomeValues.SoldByAnother,
        ArchiveOutcomeValues.AutoNoContact => ArchiveOutcomeValues.AutoNoContact,
        _ => ArchiveOutcomeValues.Unknown
    };
    public static string GetArchiveOutcomeValue(string? outcome) => NormalizeArchiveOutcome(outcome);
    public static string GetArchiveOutcomeDisplay(string? outcome) => NormalizeArchiveOutcome(outcome) switch
    {
        ArchiveOutcomeValues.AutoNoContact => AutoArchiveOutcome,
        ArchiveOutcomeValues.Sold => ArchiveOutcomeSold,
        ArchiveOutcomeValues.NotSold => ArchiveOutcomeNotSold,
        ArchiveOutcomeValues.NotALead => ArchiveOutcomeNotALead,
        ArchiveOutcomeValues.SoldByAnother => ArchiveOutcomeSoldByAnother,
        _ => ArchiveOutcomeUnknown
    };
    public static bool IsSoldArchiveOutcome(string? outcome) =>
        NormalizeArchiveOutcome(outcome) == ArchiveOutcomeValues.Sold;
    public static bool IsSoldByAnotherArchiveOutcome(string? outcome) =>
        NormalizeArchiveOutcome(outcome) == ArchiveOutcomeValues.SoldByAnother;
    public static string SaleConductsPrompt =>
        Language == AppLanguage.English
            ? "What contributed to this sale? (separate multiple with comma)"
            : "מה תרם למכירה? (הפרד עם פסיק)";
    public static string SaleConductsPlaceholder =>
        Language == AppLanguage.English ? "e.g. WhatsApp, follow-up call" : "לדוגמה: וואטסאפ, שיחת מעקב";
    public static string SaleConductsEdit =>
        Language == AppLanguage.English ? "Edit Sale Conducts" : "ערוך תורמי מכירה";
    public static string SaleConductsLabel =>
        Language == AppLanguage.English ? "Sale conducts:" : "תורמי מכירה:";
    public static string ArchivedClients => Language == AppLanguage.English ? "Archived Clients"  : "לקוחות בארכיון";
    public static string ChangeArchiveOutcome => Language == AppLanguage.English
        ? "Change outcome" : "שינוי תוצאה";
    public static string LinkedSaleQuestion => Language == AppLanguage.English
        ? "What should happen to the linked sale?" : "מה לעשות עם המכירה המקושרת?";
    public static string DeleteLinkedSale => Language == AppLanguage.English
        ? "Delete linked sale" : "מחיקת המכירה המקושרת";
    public static string KeepUnlinkedSale => Language == AppLanguage.English
        ? "Keep as sale without lead" : "שמירה כמכירה ללא ליד";
    public static string ViewLinkedSale => Language == AppLanguage.English
        ? "View sale" : "הצגת מכירה";
    public static string ArchivedCardEdit => Language == AppLanguage.English ? "Edit" : "עריכה";
    public static string ArchivedCardOutcome => Language == AppLanguage.English ? "Outcome" : "תוצאה";
    public static string ArchivedCardSale => Language == AppLanguage.English ? "Sale" : "מכירה";
    public static string ArchivedCardRestore => Language == AppLanguage.English ? "Restore" : "שחזור";
    public static string ArchivedCardDetails(string? phone, string? clientNumber, string? notes) =>
        string.Join(" · ", new[] { phone, clientNumber, notes }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
    public static string ArchivedLeadUnavailable => Language == AppLanguage.English
        ? "This archived lead is no longer available." : "הליד בארכיון כבר אינו זמין.";
    public static string ArchivedOn      => Language == AppLanguage.English ? "Archived:"         : "בוארכב:";
    public static string Restore         => Language == AppLanguage.English ? "Restore"           : "שחזר";
    public static string RestoreFollowUpDate => Language == AppLanguage.English
        ? "Choose a new follow-up date"
        : "בחר תאריך מעקב חדש";
    public static string PickDate        => Language == AppLanguage.English ? "Pick date"         : "בחר תאריך";
    public static string Confirm         => Language == AppLanguage.English ? "Confirm"           : "אישור";
    public static string CalendarTitle   => Language == AppLanguage.English ? "Calendar"          : "לוח שנה";
    public static string CalendarLeadsTab => Language == AppLanguage.English ? "Leads" : "לידים";
    public static string CalendarSalesNotConnected => Language == AppLanguage.English
        ? "Sales not connected" : "מכירות ללא חיבור";
    public static string CalendarSalesTab(int count) => Language == AppLanguage.English
        ? $"{CalendarSalesNotConnected} ({AppLayout.FixedText(count)})"
        : $"{CalendarSalesNotConnected} ({AppLayout.FixedText(count)})";
    public static string CalendarNoFollowUpDate(int count) => Language == AppLanguage.English
        ? $"No follow-up date ({AppLayout.FixedText(count)})"
        : $"ללא תאריך מעקב ({AppLayout.FixedText(count)})";
    public static string CalendarOpensOn => Language == AppLanguage.English
        ? "Calendar opens on" : "לוח השנה נפתח על";
    public static string CalendarDayChipLimitSetting => Language == AppLanguage.English
        ? "Leads shown per Calendar day" : "מספר לידים מוצגים בכל יום בלוח השנה";
    public static string CalendarMoreChips(int hidden) => Language == AppLanguage.English
        ? $"+{AppLayout.FixedText(hidden)} more"
        : $"+{AppLayout.FixedText(hidden)} נוספים";
    public static string NoSalesOnCalendarDay => Language == AppLanguage.English
        ? "No not-connected sales on this day" : "אין מכירות ללא חיבור ביום זה";
    public static string CalendarNoDateSalesTitle => Language == AppLanguage.English
        ? "Sales without a follow-up date" : "מכירות ללא תאריך מעקב";
    public static string CalendarSaleChip(string name, IEnumerable<string> types) =>
        name + " · " + string.Join(", ", types);
    public static IReadOnlyList<string> DayHeaders => Language == AppLanguage.English
        ? ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"]
        : ["א׳", "ב׳", "ג׳", "ד׳", "ה׳", "ו׳", "ש׳"];
    public static string LeadTotal(int total) => $" {AppLayout.FixedText(total)}";
    public static string LeadToday(int count) => Language == AppLanguage.English ? $"Today: {AppLayout.FixedText(count)}" : $"היום: {AppLayout.FixedText(count)}";
    public static string LeadOneDay(int count) => $"{OneDay}: {AppLayout.FixedText(count)}";
    public static string LeadTwoToThreeDays(int count) => $"{TwoToThreeDays}: {AppLayout.FixedText(count)}";
    public static string LeadFourToSixDays(int count) => $"{FourToSixDays}: {AppLayout.FixedText(count)}";
    public static string LeadSevenDaysPlus(int count) => $"{SevenDaysPlus}: {AppLayout.FixedText(count)}";
    public static string Postpone        => Language == AppLanguage.English ? "Postpone"           : "דחייה";
    public static string Select          => Language == AppLanguage.English ? "Select"             : "בחירה";
    public static string SelectAll       => Language == AppLanguage.English ? "Select all"         : "בחר הכול";
    public static string Clear           => Language == AppLanguage.English ? "Clear"              : "נקה";
    public static string SelectedCount(int count) => Language == AppLanguage.English
        ? $"Selected: {count}"
        : $"נבחרו: {count}";
    public static string ArchiveSelected => Language == AppLanguage.English
        ? "Archive selected"
        : "העבר נבחרים לארכיון";
    public static string PostponeSelected => Language == AppLanguage.English
        ? "Postpone selected"
        : "דחה נבחרים";
    public static string BulkArchiveTitle => Language == AppLanguage.English
        ? "Archive selected leads"
        : "העברת לידים נבחרים לארכיון";
    public static string BulkPostponeTitle => Language == AppLanguage.English
        ? "Postpone selected leads"
        : "דחיית לידים נבחרים";
    public static string Called          => Language == AppLanguage.English ? "Called"             : "בוצעה שיחה";
    public static string ChooseOutcome   => Language == AppLanguage.English ? "Choose outcome"     : "בחר תוצאה";
    public static string SetAllOutcomesTo => Language == AppLanguage.English
        ? "Set all outcomes to"
        : "הגדר את כל התוצאות ל";
    public static string SetAllDatesTo => Language == AppLanguage.English
        ? "Set all dates to"
        : "הגדר את כל התאריכים ל";
    public static string AllLeads => Language == AppLanguage.English ? "All leads" : "כל הלידים";
    public static string ShiftAllBy => Language == AppLanguage.English ? "Shift all by" : "הזז את כל התאריכים ב";
    public static string MarkAllCalled => Language == AppLanguage.English ? "Mark all called" : "סמן שבוצעה שיחה לכולם";
    public static string UnmarkAllCalled => Language == AppLanguage.English ? "Unmark all called" : "בטל סימון שיחה לכולם";
    public static string BulkPostponeLeadDetail(string title, string notes) =>
        string.IsNullOrWhiteSpace(notes) ? title : $"{title} · {notes}";
    public static string Yes             => Language == AppLanguage.English ? "Yes"                : "כן";
    public static string No              => Language == AppLanguage.English ? "No"                 : "לא";
    public static string DidYouCall      => Language == AppLanguage.English ? "Did you call?"      : "התקשרת?";
    public static string AddOneDay       => $"{AppLayout.FixedText("+1")} " + (Language == AppLanguage.English ? "day" : "יום");
    public static string AddThreeDays    => $"{AppLayout.FixedText("+3")} " + (Language == AppLanguage.English ? "days" : "ימים");
    public static string AddSevenDays    => $"{AppLayout.FixedText("+7")} " + (Language == AppLanguage.English ? "days" : "ימים");
    public static string AddThirtyDays   => $"{AppLayout.FixedText("+30")} " + (Language == AppLanguage.English ? "days" : "ימים");
    public static string SubtractOneDay  => $"{AppLayout.FixedText("-1")} " + (Language == AppLanguage.English ? "day" : "יום");
    public static string SubtractThreeDays => $"{AppLayout.FixedText("-3")} " + (Language == AppLanguage.English ? "days" : "ימים");
    public static string SubtractSevenDays => $"{AppLayout.FixedText("-7")} " + (Language == AppLanguage.English ? "days" : "ימים");
    public static string SubtractThirtyDays => $"{AppLayout.FixedText("-30")} " + (Language == AppLanguage.English ? "days" : "ימים");
    public static string CallAttempts(int n) => Language == AppLanguage.English
        ? $"Call attempts: {AppLayout.FixedText(n)}" : $"ניסיונות שיחה: {AppLayout.FixedText(n)}";
    public static string DaysSinceCalledLabel(int days) =>
        Language == AppLanguage.English
            ? (days == 0 ? " today" : $" {AppLayout.FixedText($"{days}d")} ago")
            : (days == 0 ? " היום" : $" לפני {AppLayout.FixedText($"{days}י")}");
    public static string LeadStatStrip(int total, int today, int d1, int d2To3, int d4Plus) =>
        Language == AppLanguage.English
            ? $" {total}  |  Today: {today}  |  1d: {d1}  |  2-3d: {d2To3}  |  4d+: {d4Plus}"
            : $" {total}  |  היום: {today}  |  1י: {d1}  |  2-3י: {d2To3}  |  4י+: {d4Plus}";
    public static string TitlePlaceholder   => Language == AppLanguage.English ? "Title"          : "כותרת";
    public static string NamePlaceholder    => Language == AppLanguage.English ? "Name"           : "שם";
    public static string PhonePlaceholder   => Language == AppLanguage.English ? "Phone number"   : "מספר טלפון";
    public static string ClientNumPlaceholder => Language == AppLanguage.English ? "Client number" : "מספר לקוח";
    public static string NotesPlaceholder   => Language == AppLanguage.English ? "Notes"          : "הערות";
    public static string CopyTitleToNotes   => Language == AppLanguage.English ? "↓ Copy Title to Notes" : "↓ העתק כותרת להערות";
    public static string CategoryLabel      => Language == AppLanguage.English ? "Category"            : "קטגוריה";
    public static string AllCategories      => Language == AppLanguage.English ? "All"                 : "הכל";
    public static string NoCategoryOption   => Language == AppLanguage.English ? "— No Category —"     : "— ללא קטגוריה —";
    public static string AddCategory        => Language == AppLanguage.English ? "+ Add Category"       : "+ הוסף קטגוריה";
    public static string CategoryName       => Language == AppLanguage.English ? "Category name"        : "שם קטגוריה";
    public static string ScheduledDate      => Language == AppLanguage.English ? "Scheduled Date" : "תאריך מתוכנן";
    public static string ClosingChanceLabel => Language == AppLanguage.English ? "Closing chance (0-100%)" : "סיכוי סגירה (0-100%)";
    public static string ClosingChanceError => Language == AppLanguage.English ? "Closing chance must be a number between 0 and 100." : "סיכוי הסגירה חייב להיות מספר בין 0 ל-100.";
    public static string AddClientTitle     => Language == AppLanguage.English ? "Add Client"     : "הוסף לקוח";
    public static string EditClientTitle    => Language == AppLanguage.English ? "Edit Client"    : "ערוך לקוח";
    public static string Save               => Language == AppLanguage.English ? "Save"           : "שמור";
    public static string LogCallBtn         => Language == AppLanguage.English ? "Log call attempt" : "רשום ניסיון שיחה";
    public static string LogCallTitle       => Language == AppLanguage.English ? "Log call attempt" : "רשום ניסיון שיחה";
    public static string LogCallMsg         => Language == AppLanguage.English
        ? "Record one call attempt? Include unanswered calls, busy lines, voicemail, and answered calls."
        : "לרשום ניסיון שיחה? כולל שיחות ללא מענה, קו תפוס, תא קולי ושיחות שנענו.";
    public static string LogAttempt         => Language == AppLanguage.English ? "Log attempt"   : "רשום";
    public static string Cancel             => Language == AppLanguage.English ? "Cancel"         : "ביטול";
    public static string CallLogged         => Language == AppLanguage.English ? "Call attempt logged" : "ניסיון שיחה נרשם";
    public static string Ok                 => Language == AppLanguage.English ? "OK"             : "אישור";
    public static string Error              => Language == AppLanguage.English ? "Error"          : "שגיאה";
    public static string DeleteClient       => Language == AppLanguage.English ? "Delete Client"  : "מחק לקוח";
    public static string Delete             => Language == AppLanguage.English ? "Delete"         : "מחק";
    public static string DeleteMsg(string name) => Language == AppLanguage.English
        ? $"Delete {name}?" : $"למחוק את {name}?";
    public static string NameRequired       => Language == AppLanguage.English ? "Name is required." : "שם הוא שדה חובה.";
    public static string NotesRequired      => Language == AppLanguage.English ? "Notes are required." : "הערות הן שדה חובה.";
    public static string Mismatch           => Language == AppLanguage.English ? "Mismatch"       : "אי התאמה";
    public static string ConfirmPhone       => Language == AppLanguage.English ? "Confirm Phone Number" : "אמת מספר טלפון";
    public static string ConfirmPhoneMsg    => Language == AppLanguage.English
        ? "Re-enter the phone number to verify:" : "הזן שוב את מספר הטלפון לאימות:";
    public static string PhoneMismatchMsg   => Language == AppLanguage.English
        ? "Phone numbers do not match. Please try again." : "מספרי הטלפון אינם תואמים. נסה שוב.";
    public static string PhoneLengthError   => Language == AppLanguage.English
        ? "Phone number must be exactly 10 digits." : "מספר הטלפון חייב להיות בדיוק 10 ספרות.";
    public static string ConfirmClientNum   => Language == AppLanguage.English ? "Confirm Client Number" : "אמת מספר לקוח";
    public static string ConfirmClientNumMsg => Language == AppLanguage.English
        ? "Re-enter the client number to verify:" : "הזן שוב את מספר הלקוח לאימות:";
    public static string ClientNumMismatchMsg => Language == AppLanguage.English
        ? "Client numbers do not match. Please try again." : "מספרי הלקוח אינם תואמים. נסה שוב.";
    public static string ClientNumLengthError => Language == AppLanguage.English
        ? "Client number must be exactly 10 digits." : "מספר הלקוח חייב להיות בדיוק 10 ספרות.";
    public static string CouldNotLogCall(string exceptionMessage) => Language == AppLanguage.English
        ? $"Could not log the call attempt: {exceptionMessage}"
        : $"לא ניתן לרשום את ניסיון השיחה: {exceptionMessage}";

    // ── StatsPage ─────────────────────────────────────────────────────────
    public static string OverallStats => Language == AppLanguage.English ? "Overall Stats" : "סטטיסטיקה כללית";
    public static string StatsDateRange => Language == AppLanguage.English ? "Date range" : "טווח תאריכים";
    public static string StatsThisMonth => Language == AppLanguage.English ? "This month" : "החודש הזה";
    public static string StatsLastMonth => Language == AppLanguage.English ? "Last month" : "החודש שעבר";
    public static string StatsLast30Days => Language == AppLanguage.English ? "Last 30 days" : "30 הימים האחרונים";
    public static string StatsLast90Days => Language == AppLanguage.English ? "Last 90 days" : "90 הימים האחרונים";
    public static string StatsThisYear => Language == AppLanguage.English ? "This year" : "השנה הזו";
    public static string StatsAllTime => Language == AppLanguage.English ? "All time" : "כל הזמנים";
    public static string StatsCustom => Language == AppLanguage.English ? "Custom" : "מותאם אישית";
    public static string StatsStartDate => Language == AppLanguage.English ? "Start date" : "תאריך התחלה";
    public static string StatsEndDate => Language == AppLanguage.English ? "End date" : "תאריך סיום";
    public static string PointsSalesTitle => Language == AppLanguage.English ? "Points vs sales" : "נקודות מול מכירות";
    public static string PointsSalesRangeNote => Language == AppLanguage.English
        ? "Always shows the last 30 and 90 days, regardless of the Stats date range."
        : "מציג תמיד את 30 ו-90 הימים האחרונים, ללא קשר לטווח התאריכים בסטטיסטיקות.";
    public static string PointsSalesTotalPoints => Language == AppLanguage.English ? "Total points" : "סך נקודות";
    public static string PointsSalesSalesMade => Language == AppLanguage.English ? "Sales made" : "מכירות שבוצעו";
    public static string PointsSalesPointsPerSale => Language == AppLanguage.English ? "Points per sale" : "נקודות למכירה";
    public static string PointsSalesNoSales => Language == AppLanguage.English ? "No sales" : "אין מכירות";
    public static string PointsSalesCorrelation => Language == AppLanguage.English ? "Daily correlation" : "מתאם יומי";
    public static string PointsSalesWorkingDays => Language == AppLanguage.English ? "Working days" : "ימי עבודה";
    public static string PointsSalesRulePoints => Language == AppLanguage.English ? "Rule points" : "נקודות מהכלל";
    public static string PointsSalesShare => Language == AppLanguage.English ? "Share of all points" : "חלק מכלל הנקודות";
    public static string PointsSalesPointDays => Language == AppLanguage.English ? "Days with rule points" : "ימים עם נקודות מהכלל";
    public static string PointsSalesReview => Language == AppLanguage.English ? "Review" : "לבדיקה";
    public static string PointsSalesNotEnoughData => Language == AppLanguage.English ? "Not enough data" : "אין מספיק נתונים";
    public static string PointsSalesUnknownRule => Language == AppLanguage.English ? "Unnamed rule" : "כלל ללא שם";
    public static string PointsSalesCorrelationBand(string band) => band switch
    {
        "negative" => Language == AppLanguage.English ? "negative" : "שלילי",
        "none" => Language == AppLanguage.English ? "none" : "ללא קשר",
        "weak" => Language == AppLanguage.English ? "weak" : "חלש",
        "moderate" => Language == AppLanguage.English ? "moderate" : "בינוני",
        "strong" => Language == AppLanguage.English ? "strong" : "חזק",
        _ => StatsNoData
    };
    public static string PointsSalesCorrelationValue(double correlation, string band) =>
        $"{correlation.ToString("0.00", CultureInfo.InvariantCulture)} ({PointsSalesCorrelationBand(band)})";
    public static string StatsPreviousPeriod => Language == AppLanguage.English
        ? "Previous period" : "התקופה הקודמת";
    public static string StatsCloseRate => Language == AppLanguage.English ? "Close rate" : "שיעור סגירה";
    public static string StatsDecidedOutcomes => Language == AppLanguage.English
        ? "Decided outcomes" : "תוצאות שהוכרעו";
    public static string StatsDecidedNotSold => Language == AppLanguage.English
        ? "Decided not sold" : "תוצאות שהוכרעו ללא מכירה";
    public static string StatsNoData => Language == AppLanguage.English ? "No data" : "אין נתונים";
    public static string StatsPercentValue(double value) =>
        AppLayout.FixedText(value.ToString("0.#", CultureInfo.InvariantCulture) + "%");
    public static string StatsPreviousValue(string value) => Language == AppLanguage.English
        ? $"Previous: {value}" : $"קודם: {value}";
    public static string StatsPreviousChange(string previous, string change) =>
        $"{StatsPreviousValue(previous)} · {change}";
    public static string StatsPercentChange(double points) => Language == AppLanguage.English
        ? $"{(points > 0 ? "↑" : points < 0 ? "↓" : "→")} {AppLayout.FixedText(Math.Abs(points).ToString("0.#", CultureInfo.InvariantCulture))} pp"
        : $"{(points > 0 ? "↑" : points < 0 ? "↓" : "→")} {AppLayout.FixedText(Math.Abs(points).ToString("0.#", CultureInfo.InvariantCulture))} נק׳ אחוז";
    public static string StatsCountChange(int count) =>
        $"{(count > 0 ? "↑" : count < 0 ? "↓" : "→")} {AppLayout.FixedText(Math.Abs(count))}";
    public static string TotalArchivedLeads => Language == AppLanguage.English ? "Total archived leads" : "סך הלידים בארכיון";
    public static string TotalSold => Language == AppLanguage.English ? "Total sold" : "סך המכירות";
    public static string Accuracy => Language == AppLanguage.English ? "Accuracy" : "דיוק";
    public static string TruePositives => Language == AppLanguage.English ? "True positives" : "חיוביים אמיתיים";
    public static string FalsePositives => Language == AppLanguage.English ? "False positives" : "חיוביים שגויים";
    public static string TrueNegatives => Language == AppLanguage.English ? "True negatives" : "שליליים אמיתיים";
    public static string FalseNegatives => Language == AppLanguage.English ? "False negatives" : "שליליים שגויים";
    public static string MonthlyBreakdown => Language == AppLanguage.English ? "Monthly Breakdown" : "פירוט חודשי";
    public static string Sold => Language == AppLanguage.English ? "Sold" : "נמכר";
    public static string NotSold => Language == AppLanguage.English ? "Not sold" : "לא נמכר";
    public static string PerRangeBreakdown => Language == AppLanguage.English ? "Per-Range Breakdown" : "פירוט לפי טווח";
    public static string RangeStats(int count, int sold, string soldPercent, string accuracy) =>
        Language == AppLanguage.English
            ? $"Count: {count}  |  Sold: {sold} ({soldPercent})  |  Accuracy: {accuracy}"
            : $"כמות: {count}  |  נמכרו: {sold} ({soldPercent})  |  דיוק: {accuracy}";

    // ── Auth and backup services ──────────────────────────────────────────
    public static string UsernameTooShort => Language == AppLanguage.English ? "Username must be at least 3 characters." : "שם המשתמש חייב להכיל לפחות 3 תווים.";
    public static string PasswordTooShort => Language == AppLanguage.English ? "Password must be at least 4 characters." : "הסיסמה חייבת להכיל לפחות 4 תווים.";
    public static string DatabasePasswordMismatch => Language == AppLanguage.English ? "This database already exists and cannot be opened with that password." : "מסד הנתונים כבר קיים ולא ניתן לפתוח אותו באמצעות סיסמה זו.";
    public static string UsernameExists => Language == AppLanguage.English ? "Username already exists." : "שם המשתמש כבר קיים.";
    public static string BackupDatabasesFailed(string message) => Language == AppLanguage.English ? $"Failed to backup databases:\n{message}" : $"גיבוי מסדי הנתונים נכשל:\n{message}";
    public static string ManualBackupSuccess(string backupSet, string location) => Language == AppLanguage.English
        ? $"Databases backed up successfully!\n\nBackup set: {backupSet}\nLocation: {location}\n\n🔒 Both database files remain encrypted with your login password."
        : $"מסדי הנתונים גובו בהצלחה!\n\nערכת גיבוי: {backupSet}\nמיקום: {location}\n\n🔒 שני קובצי מסד הנתונים נשארים מוצפנים באמצעות סיסמת הכניסה שלך.";
    public static string RestoredFiles(bool includesLeads) => Language == AppLanguage.English
        ? (includesLeads ? "the account and lead databases" : "the account database; the current lead database was left unchanged")
        : (includesLeads ? "מסדי הנתונים של החשבון והלידים" : "מסד הנתונים של החשבון; מסד נתוני הלידים הנוכחי נשאר ללא שינוי");
    public static string RestoreSuccess(string files, string source) => Language == AppLanguage.English
        ? $"Backup restored successfully: {files}.\n\nSource: {source}\n\n⚠️ RESTART THE APP to use the restored data."
        : $"הגיבוי שוחזר בהצלחה: {files}.\n\nמקור: {source}\n\n⚠️ יש להפעיל מחדש את היישום כדי להשתמש בנתונים ששוחזרו.";
    public static string RestoreFailed(string exceptionMessage) => Language == AppLanguage.English ? $"Restore failed:\n{exceptionMessage}" : $"השחזור נכשל:\n{exceptionMessage}";
    public static string RestoreAndRollbackFailed(string restoreError, string rollbackError) => Language == AppLanguage.English
        ? $"Restore failed: {restoreError}\nRollback also failed: {rollbackError}"
        : $"השחזור נכשל: {restoreError}\nגם החזרה לאחור נכשלה: {rollbackError}";
    public static string NoDatabaseFiles => Language == AppLanguage.English ? "No database files found" : "לא נמצאו קובצי מסד נתונים";
    public static string DatabasesDeleted => Language == AppLanguage.English ? "Account and lead databases deleted.\n\n⚠️ RESTART THE APP before restoring a backup." : "מסדי הנתונים של החשבון והלידים נמחקו.\n\n⚠️ יש להפעיל מחדש את היישום לפני שחזור גיבוי.";
    public static string DeleteDatabasesFailed(string exceptionMessage) => Language == AppLanguage.English ? $"Failed to delete databases:\n{exceptionMessage}" : $"מחיקת מסדי הנתונים נכשלה:\n{exceptionMessage}";
    public static string NoAccountDatabase => Language == AppLanguage.English ? "No account database to backup" : "אין מסד נתוני חשבון לגיבוי";
    public static string NoLeadDatabase => Language == AppLanguage.English ? "No lead database to backup" : "אין מסד נתוני לידים לגיבוי";
    public static string BackupCreated(string folderName) => Language == AppLanguage.English ? $"Backup created: {folderName}" : $"הגיבוי נוצר: {folderName}";
    public static string BackupCreationFailed(string exceptionMessage) => Language == AppLanguage.English ? $"Backup failed: {exceptionMessage}" : $"הגיבוי נכשל: {exceptionMessage}";
    public static string BackupMissingAccount => Language == AppLanguage.English ? "Backup set does not contain the account database" : "ערכת הגיבוי אינה מכילה את מסד הנתונים של החשבון";
    public static string BackupMissingLeads => Language == AppLanguage.English ? "Backup set is incomplete and does not contain the lead database" : "ערכת הגיבוי אינה מלאה ואינה מכילה את מסד נתוני הלידים";
    public static string BackupNotFound => Language == AppLanguage.English ? "Backup file or set not found" : "קובץ או ערכת הגיבוי לא נמצאו";
    public static string OnlyDatabaseBackups => Language == AppLanguage.English ? "Only database backup files can be restored" : "ניתן לשחזר רק קובצי גיבוי של מסד נתונים";
    public static string MustCallTitle => Language == AppLanguage.English ? "Must call" : "חובה להתקשר";
    public static string MarkMustCall => Language == AppLanguage.English ? "Mark must call" : "סמן כחובה להתקשר";
    public static string UnmarkMustCall => Language == AppLanguage.English ? "Unmark must call" : "בטל חובה להתקשר";
    public static string MarkMustCallCompact => Language == AppLanguage.English ? "☆" : "☆";
    public static string LabelsHeading => Language == AppLanguage.English ? "Labels" : "תוויות";
    public static string AddLabel => Language == AppLanguage.English ? "Add label" : "הוסף תווית";
    public static string EditLabel => Language == AppLanguage.English ? "Edit label" : "ערוך תווית";
    public static string SetLabel => Language == AppLanguage.English ? "Set label" : "הגדר תווית";
    public static string SetNamedLabel(string name) => Language == AppLanguage.English
        ? $"Set label {name}" : $"הגדר תווית {name}";
    public static string ClearLabel => Language == AppLanguage.English ? "Clear label" : "נקה תווית";
    public static string NoLabel => Language == AppLanguage.English ? "No label" : "ללא תווית";
    public static string LabelMeaningInfo => Language == AppLanguage.English ? "Info" : "מידע";
    public static string NoLeadsMatchLabel => Language == AppLanguage.English
        ? "No leads match this label filter" : "אין לידים שמתאימים לסינון התווית";
    public static string LabelName => Language == AppLanguage.English ? "Label name" : "שם התווית";
    public static string LabelMeaning => Language == AppLanguage.English ? "Meaning (optional)" : "משמעות (אופציונלי)";
    public static string LabelNotFound => Language == AppLanguage.English ? "Label no longer exists" : "התווית אינה קיימת עוד";
    public static string LabelLeadMissing => Language == AppLanguage.English ? "Lead no longer exists" : "הליד אינו קיים עוד";
    public static string DeleteLabelMessage(string name, int count) => Language == AppLanguage.English
        ? $"Delete {name}? It is used by {count} leads. Their labels will be cleared."
        : $"למחוק את {name}? התווית משויכת ל־{count} לידים. השיוך שלהם יוסר.";
    public static string BulkActionConfirm(string action, int count) => Language == AppLanguage.English
        ? $"{action} on {count} leads?" : $"{action} עבור {count} לידים?";
    public static string SelectMonth => Language == AppLanguage.English ? "Select all in this month" : "בחר את כל הלידים בחודש זה";
    public static string SelectDay => Language == AppLanguage.English ? "Select day" : "בחר יום";
    public static string CalendarPointsBadge(int points) => $"★ {AppLayout.FixedText(points)}";
    public static string CalendarDayPoints(int points, bool expanded) => Language == AppLanguage.English
        ? $"★ {points} points {(expanded ? "▾" : "▸")}"
        : $"★ {AppLayout.FixedText(points)} נקודות {(expanded ? "▾" : "▸")}";
    public static string CalendarUnassignedPoints(string stat, int points) => Language == AppLanguage.English
        ? $"Other points{(string.IsNullOrWhiteSpace(stat) ? "" : $" · {stat}")}: {RewardPointsTotal(points)}"
        : $"נקודות אחרות{(string.IsNullOrWhiteSpace(stat) ? "" : $" · {stat}")}: {RewardPointsTotal(points)}";
    public static string PointBreakdownComparisonAverage(double difference) => Language == AppLanguage.English
        ? $"{AppLayout.FixedText(difference.ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture))} vs avg"
        : $"{AppLayout.FixedText(difference.ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture))} לעומת ממוצע";
    public static string PointBreakdownComparisonPrevious(int difference) => Language == AppLanguage.English
        ? $"{AppLayout.FixedText(difference.ToString("+0;-0;0", CultureInfo.InvariantCulture))} vs yesterday"
        : $"{AppLayout.FixedText(difference.ToString("+0;-0;0", CultureInfo.InvariantCulture))} לעומת אתמול";
    public static string PointBreakdownSeparator => "·";
    public static string PointBreakdownExpand(bool expanded) => Language == AppLanguage.English
        ? expanded ? "Show less ▴" : "Show more ▾"
        : expanded ? "הצג פחות ▴" : "הצג עוד ▾";
    public static string PointBreakdownNotEarnedToday(string names) => Language == AppLanguage.English
        ? $"Not earned today: {names}"
        : $"לא הושגו היום: {names}";
    public static string PointBreakdownOther => Language == AppLanguage.English ? "Other" : "אחר";
    public static string PointBreakdownShare(double percent) =>
        AppLayout.FixedText(percent.ToString("0.#", CultureInfo.InvariantCulture) + "%");
    public static string PointBreakdownName(string type, string stat, string denominator) =>
        type == RewardRuleTypes.Ratio ? $"{stat} / {denominator}" : stat;
    public static string PointBreakdownCalculation(string type, int units, int perUnit,
        string percentage, string rate, int denominator, int target, string threshold) =>
        Language == AppLanguage.English ? type switch
        {
            RewardRuleTypes.PercentOfStat => $"{units} × {percentage}%",
            RewardRuleTypes.Ratio => $"{units} / {denominator} × {rate} points per percent",
            RewardRuleTypes.DailyGoal => $"{units} / {target} · goal at {threshold}%",
            _ => $"{units} × {perUnit}"
        } : type switch
        {
            RewardRuleTypes.PercentOfStat => $"{AppLayout.FixedText(units)} × {percentage}%",
            RewardRuleTypes.Ratio => $"{AppLayout.FixedText(units)} / {AppLayout.FixedText(denominator)} × {rate} נקודות לאחוז",
            RewardRuleTypes.DailyGoal => $"{AppLayout.FixedText(units)} / {AppLayout.FixedText(target)} · יעד ב-{threshold}%",
            _ => $"{AppLayout.FixedText(units)} × {AppLayout.FixedText(perUnit)}"
        };
    public static string PointBreakdownGoalMarker(string threshold, bool reached) => Language == AppLanguage.English
        ? $"{(reached ? "✓ reached" : "not reached")} · {threshold}%"
        : $"{(reached ? "✓ הושג" : "לא הושג")} · {threshold}%";
    public static string PointBreakdownRatio(int units, int denominator, double percent) => Language == AppLanguage.English
        ? $"{units} / {denominator} · {percent.ToString("0.#", CultureInfo.InvariantCulture)}%"
        : $"{AppLayout.FixedText(units)} / {AppLayout.FixedText(denominator)} · {percent.ToString("0.#", CultureInfo.InvariantCulture)}%";
    public static string PointBreakdownPercent(int units, string percent) => Language == AppLanguage.English
        ? $"{units} × {percent}% of the stat"
        : $"{AppLayout.FixedText(units)} × {percent}% מהנתון";
    public static string PointBreakdownCalculated(int calculated, int awarded) => Language == AppLanguage.English
        ? $"Calculated {calculated} · awarded {awarded}"
        : $"חושבו {AppLayout.FixedText(calculated)} · הוענקו {AppLayout.FixedText(awarded)}";
    public static string PointBreakdownDisabled => RewardDisabled;
    public static string PointBreakdownDisabledSuffix => Language == AppLanguage.English
        ? " · disabled" : " · כבוי";
    public static string NoLeadsOnCalendarDay => Language == AppLanguage.English
        ? "No leads on this day" : "אין לידים ביום הזה";
    public static string NoLabels => Language == AppLanguage.English ? "No labels yet" : "עדיין אין תוויות";
    public static string NewLabelOption => Language == AppLanguage.English ? "＋ New label" : "＋ תווית חדשה";
    public static string LabelColors => Language == AppLanguage.English ? "Label colors" : "צבעי תווית";
    public static string UnmarkMustCallCompact => Language == AppLanguage.English ? "★" : "★";
    public static string MustCallEmpty => Language == AppLanguage.English ? "No must-call leads" : "אין לידים שחובה להתקשר אליהם";
    public static string MustCallCount(int count) => Language == AppLanguage.English
        ? $"Must call ({count})" : $"חובה להתקשר ({count})";
    public static string MustCallCardAges(int? flaggedDays, int? lastCallDays)
    {
        string lastCall = Language == AppLanguage.English
            ? lastCallDays.HasValue
                ? lastCallDays.Value == 0 ? "today" : $"{AppLayout.FixedText(lastCallDays.Value)} days ago"
                : "never called"
            : lastCallDays.HasValue
                ? lastCallDays.Value == 0 ? "היום" : $"לפני {AppLayout.FixedText(lastCallDays.Value)} ימים"
                : "מעולם לא התקשרו";
        string lastCallText = Language == AppLanguage.English
            ? $"Last call: {lastCall}" : $"שיחה אחרונה: {lastCall}";
        if (!flaggedDays.HasValue) return lastCallText;
        string flagged = Language == AppLanguage.English
            ? flaggedDays.Value == 0 ? "today" : $"{AppLayout.FixedText(flaggedDays.Value)} days ago"
            : flaggedDays.Value == 0 ? "היום" : $"לפני {AppLayout.FixedText(flaggedDays.Value)} ימים";
        return Language == AppLanguage.English
            ? $"Flagged: {flagged} · {lastCallText}"
            : $"סומן: {flagged} · {lastCallText}";
    }
    public static string ShowMoreMustCall(int hiddenCount) => Language == AppLanguage.English
        ? $"Show {AppLayout.FixedText(hiddenCount)} more ▾"
        : $"הצג עוד {AppLayout.FixedText(hiddenCount)} ▾";
    public static string ShowLessMustCall => Language == AppLanguage.English
        ? "Show less ▴" : "הצג פחות ▴";
    public static string OpenMustCall => Language == AppLanguage.English ? "Open Must call" : "פתח חובה להתקשר";
    public static string AutoArchivePausedMustCall => Language == AppLanguage.English
        ? "Auto-archive paused: must call" : "הארכוב האוטומטי מושהה: חובה להתקשר";
    public static string ExpiredMustCallWarning(int count) => Language == AppLanguage.English
        ? $"{count} must-call lead(s) are in Expired. Review them there; they were not moved automatically."
        : $"{count} לידים שחובה להתקשר אליהם נמצאים בפגי תוקף. יש לבדוק אותם שם; הם לא הועברו אוטומטית.";
    public static string SalesTitle => Language == AppLanguage.English ? "Sales" : "מכירות";
    public static string AddSale => Language == AppLanguage.English ? "Add sale" : "הוסף מכירה";
    public static string AddSeveralSales => Language == AppLanguage.English
        ? "Add several sales" : "הוסף כמה מכירות";
    public static string BatchSalesThisMonth => Language == AppLanguage.English
        ? "This month" : "החודש הזה";
    public static string BatchSalesLastMonth => Language == AppLanguage.English
        ? "Last month" : "החודש הקודם";
    public static string BatchSalesMonth => Language == AppLanguage.English
        ? "Sale month" : "חודש המכירות";
    public static string BatchSalesAddRow => Language == AppLanguage.English
        ? "Add row" : "הוסף שורה";
    public static string BatchSalesRemoveRow => Language == AppLanguage.English
        ? "Remove row" : "הסר שורה";
    public static string BatchSalesSaveAll => Language == AppLanguage.English
        ? "Save all" : "שמור הכל";
    public static string BatchSalesProblemSummary(int rows, int problems) => Language == AppLanguage.English
        ? $"{AppLayout.FixedText(rows)} {(rows == 1 ? "sale" : "sales")} · {AppLayout.FixedText(problems)} {(problems == 1 ? "problem" : "problems")}"
        : $"{AppLayout.FixedText(rows)} {(rows == 1 ? "מכירה" : "מכירות")} · {AppLayout.FixedText(problems)} {(problems == 1 ? "בעיה" : "בעיות")}";
    public static string BatchSalesNextProblem => Language == AppLanguage.English
        ? "Go to next problem" : "עבור לבעיה הבאה";
    public static string BatchSalesJustAdded => Language == AppLanguage.English
        ? "Just added" : "נוספו כעת";
    public static string SaleImportCopyPrompt => Language == AppLanguage.English
        ? "Copy LLM prompt" : "העתק הנחיה למודל שפה";
    public static string SaleImportPasteSales => Language == AppLanguage.English
        ? "Paste sales" : "הדבק מכירות";
    public static string SaleImportPasteBox => Language == AppLanguage.English
        ? "Paste sales JSON" : "הדבק JSON של מכירות";
    public static string SaleImportPromptPreview => Language == AppLanguage.English
        ? "Sales prompt preview" : "תצוגה מקדימה של הנחיית המכירות";
    public static string SaleImportPromptInstruction => Language == AppLanguage.English
        ? "Turn the sales in the notes below into the exact JSON format shown. Output only the JSON array. Invent nothing. Leave unknown text, date and list fields empty. Set connected to true only when connection is stated; otherwise use false. Use only the listed sale type and conduct names."
        : "הפוך את המכירות בהערות שלמטה למבנה ה־JSON המדויק שמוצג. החזר רק מערך JSON. אין להמציא פרטים. השאר שדות טקסט, תאריך ורשימות ריקים כשאין מידע. קבע connected כ־true רק אם צוין שנוצר קשר; אחרת השתמש ב־false. השתמש רק בשמות סוגי המכירה והפעולות המופיעים ברשימות.";
    public static string SaleImportPromptFormat => Language == AppLanguage.English
        ? "Exact format: one object per sale. Dates use yyyy-MM-dd; follow_up_date may also use yyyy-MM-dd HH:mm. Leave connected_date and follow_up_date empty when not stated."
        : "מבנה מדויק: אובייקט אחד לכל מכירה. תאריכים בפורמט yyyy-MM-dd; follow_up_date יכול לכלול גם שעה בפורמט yyyy-MM-dd HH:mm. השאר connected_date ו־follow_up_date ריקים כשלא צוינו.";
    public static string SaleImportAllowedTypes => Language == AppLanguage.English
        ? "Allowed sale type names:" : "שמות סוגי מכירה מותרים:";
    public static string SaleImportAllowedConducts => Language == AppLanguage.English
        ? "Allowed conduct names:" : "שמות פעולות מותרות:";
    public static string SaleImportExample => Language == AppLanguage.English
        ? "Example (use the available names above):" : "דוגמה (עם השמות הזמינים למעלה):";
    public static string SaleImportExampleName => Language == AppLanguage.English
        ? "Example customer" : "לקוח לדוגמה";
    public static string SaleImportExampleNumber => "0000000000";
    public static string SaleImportNotesMarker => Language == AppLanguage.English
        ? "PASTE YOUR SALES NOTES BELOW:\n"
        : "הדבק כאן למטה את ההערות שלך על המכירות:\n";
    public static string SaleImportInvalidJson => Language == AppLanguage.English
        ? "Invalid sales JSON. Paste a JSON array of sale objects. No rows were added."
        : "JSON המכירות אינו תקין. יש להדביק מערך JSON של מכירות. לא נוספו שורות.";
    public static string SaleImportNoRows => Language == AppLanguage.English
        ? "The JSON array has no sales to add." : "מערך ה־JSON אינו מכיל מכירות להוספה.";
    public static string SaleImportMissingDate => Language == AppLanguage.English
        ? "Sale date is missing. Choose a date." : "חסר תאריך מכירה. יש לבחור תאריך.";
    public static string SaleImportInvalidDate(string value) => Language == AppLanguage.English
        ? $"Invalid sale date: {value}. Choose a date."
        : $"תאריך מכירה לא תקין: {value}. יש לבחור תאריך.";
    public static string SaleImportInvalidFollowUpDate(string value) => Language == AppLanguage.English
        ? $"Invalid follow-up date: {value}. Choose a date and time or clear it."
        : $"תאריך מעקב לא תקין: {value}. יש לבחור תאריך ושעה או לנקות אותו.";
    public static string SaleImportUnknownType(string value) => Language == AppLanguage.English
        ? $"Unknown sale type: {value}. Choose a saved type."
        : $"סוג מכירה לא מוכר: {value}. יש לבחור סוג שמור.";
    public static string SaleImportUnknownConduct(string value) => Language == AppLanguage.English
        ? $"Unknown conduct: {value}. Choose a saved conduct."
        : $"פעולה לא מוכרת: {value}. יש לבחור פעולה שמורה.";
    public static string SaleImportConnectedDateDefaulted => Language == AppLanguage.English
        ? "Connected date was missing or invalid. Review the shown date before saving."
        : "תאריך החיבור היה חסר או לא תקין. יש לבדוק את התאריך המוצג לפני השמירה.";
    public static string SaleImportAcceptConnectedDate => Language == AppLanguage.English
        ? "Use shown connected date" : "השתמש בתאריך החיבור המוצג";
    public static string SaleImportAcceptSaleDate => Language == AppLanguage.English
        ? "Use shown sale date" : "השתמש בתאריך המכירה המוצג";
    public static string BatchSalesRow(int number) => Language == AppLanguage.English
        ? $"Sale {AppLayout.FixedText(number)}" : $"מכירה {AppLayout.FixedText(number)}";
    public static string BatchSalesEmpty => Language == AppLanguage.English
        ? "Add at least one sale row." : "יש להוסיף לפחות שורת מכירה אחת.";
    public static string BatchSalesSaveFailed => Language == AppLanguage.English
        ? "The sales could not be saved. No sales from this batch were added."
        : "לא ניתן לשמור את המכירות. לא נוספה אף מכירה מהקבוצה.";
    public static string BatchSalesConfirmationTitle(int count) => Language == AppLanguage.English
        ? $"Save {AppLayout.FixedText(count)} sales?"
        : $"לשמור {AppLayout.FixedText(count)} מכירות?";
    public static string BatchSalesConfirmationRow(DateTime date, string name,
        string types, bool connected) =>
        $"{AppLayout.FixedText(date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))} · {name} · {types} · " +
        (connected ? Connected : NotConnected);
    public static string BatchSalesTypeNames(IEnumerable<string> names) => string.Join(", ", names);
    public static string BatchSalesNameAndNumber(string name, string clientNumber) =>
        $"{name} · {clientNumber}";
    public static string EditSale => Language == AppLanguage.English ? "Edit sale" : "ערוך מכירה";
    public static string SaleClientNumber => Language == AppLanguage.English ? "Client number" : "מספר לקוח";
    public static string SaleDate => Language == AppLanguage.English ? "Date" : "תאריך";
    public static string SaleFollowUpDate => Language == AppLanguage.English
        ? "Follow-up date and time" : "תאריך ושעת מעקב";
    public static string SaleHasFollowUpDate => Language == AppLanguage.English
        ? "Schedule follow-up" : "קבע מעקב";
    public static string SaleChangeFollowUpDate => Language == AppLanguage.English
        ? "Change follow-up date" : "שנה תאריך מעקב";
    public static string SaleClearFollowUpDate => Language == AppLanguage.English
        ? "Clear follow-up date" : "נקה תאריך מעקב";
    public static string SaleNoFollowUpDate => Language == AppLanguage.English
        ? "No follow-up date" : "ללא תאריך מעקב";
    public static string SaleConnectedDate => Language == AppLanguage.English
        ? "Connected date" : "תאריך חיבור";
    public static string SaleEntryErrorMessage(SaleEntryError error) => error switch
    {
        SaleEntryError.NameRequired => SaleNameRequired,
        SaleEntryError.ClientNumberRequired => SaleClientRequired,
        SaleEntryError.TypeRequired => ChooseSaleType,
        SaleEntryError.OutsideSelectedMonth => Language == AppLanguage.English
            ? "Sale date must be in the selected month." : "תאריך המכירה חייב להיות בחודש שנבחר.",
        _ => ""
    };
    public static string SaleTypesHeading => Language == AppLanguage.English ? "Sale types" : "סוגי מכירה";
    public static string SaleTypeAmountTitle => Language == AppLanguage.English ? "Estimated commission" : "עמלה משוערת";
    public static string SaleTypeAmountPrompt => Language == AppLanguage.English
        ? "Amount (leave blank for none)" : "סכום (להשאיר ריק אם אין)";
    public static string SaleTypeAmountInvalid => Language == AppLanguage.English
        ? "Enter a number or leave the amount blank." : "יש להזין מספר או להשאיר את הסכום ריק.";
    public static string SaleTypePaymentBasis => Language == AppLanguage.English
        ? "Paid when" : "מועד התשלום";
    public static string SaleTypePaidOnSale => Language == AppLanguage.English
        ? "On sale" : "בעת המכירה";
    public static string SaleTypePaidOnConnection => Language == AppLanguage.English
        ? "On connection" : "בעת יצירת קשר";
    public static string SaleTypeKeepBasis(string basis) => Language == AppLanguage.English
        ? $"Keep current: {SaleTypeBasisName(basis)}" : $"השארת הקיים: {SaleTypeBasisName(basis)}";
    public static string SaleTypeCommissionEdit => Language == AppLanguage.English
        ? "Amount and payment" : "סכום ותשלום";
    public static string SaleTypeAmountsTitle => Language == AppLanguage.English
        ? "Sale type amounts" : "סכומים לפי סוג מכירה";
    public static string SaleTypeAmountsEmpty => Language == AppLanguage.English
        ? "No sale types yet" : "אין עדיין סוגי מכירה";
    public static string SaleTypeNoAmount => Language == AppLanguage.English
        ? "No amount" : "ללא סכום";
    public static string SaleTypeBasisName(string basis) => basis == "on_sale"
        ? SaleTypePaidOnSale : SaleTypePaidOnConnection;
    public static string SaleTypeMoney(decimal amount) =>
        AppLayout.FixedText("₪" + amount.ToString("#,##0.############################", CultureInfo.InvariantCulture));
    public static string SaleEstimatedEarned => Language == AppLanguage.English
        ? "Earned" : "הורווח";
    public static string SaleEstimatedPending => Language == AppLanguage.English
        ? "Pending" : "ממתין";
    public static string SaleEstimatedState(decimal earned, decimal pending,
        bool hasEarned, bool hasPending) =>
        hasEarned && hasPending
            ? $"{SaleEstimatedEarned} {SaleTypeMoney(earned)}\n{SaleEstimatedPending} {SaleTypeMoney(pending)}"
            : hasEarned ? SaleEstimatedEarned : SaleEstimatedPending;
    public static string SaleTypeCommissionSummary(decimal? amount, string basis) =>
        $"{(amount.HasValue ? SaleTypeMoney(amount.Value) : SaleTypeNoAmount)} · {SaleTypeBasisName(basis)}";
    public static string CommandSaleTypeCurrentSetup(int id, string name,
        decimal? amount, string basis) => Language == AppLanguage.English
        ? $"- {id}: {name}, amount: {(amount.HasValue ? amount.Value.ToString(CultureInfo.InvariantCulture) : "null")}, basis: {basis}"
        : $"- {id}: {name}, סכום: {(amount.HasValue ? amount.Value.ToString(CultureInfo.InvariantCulture) : "null")}, בסיס תשלום: {basis}";
    public static string EstimatedEarnings => Language == AppLanguage.English
        ? "Estimated earnings" : "הכנסות משוערות";
    public static string EstimatedEarnedMonth(DateTime month) => Language == AppLanguage.English
        ? $"Earned in {AppLayout.FixedText(month.ToString("MM/yyyy", CultureInfo.InvariantCulture))}"
        : $"הורווחו ב־{AppLayout.FixedText(month.ToString("MM/yyyy", CultureInfo.InvariantCulture))}";
    public static string EstimatedPendingAll => Language == AppLanguage.English
        ? "Pending · all pending sales" : "ממתינות · כל המכירות הממתינות";
    public static string EstimatedTypeBreakdown(int earnedCount, decimal earned,
        int pendingCount, decimal pending) => Language == AppLanguage.English
        ? $"Earned: {AppLayout.FixedText(earnedCount)} sales · {SaleTypeMoney(earned)}\nPending: {AppLayout.FixedText(pendingCount)} sales · {SaleTypeMoney(pending)}"
        : $"הורווחו: {AppLayout.FixedText(earnedCount)} מכירות · {SaleTypeMoney(earned)}\nממתינות: {AppLayout.FixedText(pendingCount)} מכירות · {SaleTypeMoney(pending)}";
    public static string ConductsHeading => Language == AppLanguage.English ? "Contributing conducts" : "פעולות שתרמו למכירה";
    public static string SalesInsights => Language == AppLanguage.English ? "Sales insights" : "תובנות מכירות";
    public static string SalesInsightsThisMonth => Language == AppLanguage.English ? "This month" : "החודש הזה";
    public static string SalesInsightsLast12Months => Language == AppLanguage.English ? "Last 12 months" : "12 החודשים האחרונים";
    public static string SalesInsightsLeadTypes => Language == AppLanguage.English ? "Lead types" : "סוגי לידים";
    public static string SalesInsightsConductIcon => "🎯";
    public static string SalesInsightsLeadIcon => "🗂";
    public static string SalesInsightsNoCategory => Language == AppLanguage.English ? "No category" : "ללא קטגוריה";
    public static string SalesInsightsAddedDirectly => Language == AppLanguage.English ? "Added directly" : "נוספה ישירות";
    public static string SalesInsightsNoData => Language == AppLanguage.English ? "No sales to show" : "אין מכירות להצגה";
    public static string SalesInsightsShowAll => Language == AppLanguage.English ? "Show all" : "הצג הכול";
    public static string SalesInsightsShowLess => Language == AppLanguage.English ? "Show less" : "הצג פחות";
    public static string SalesInsightsExpand(bool expanded) => Language == AppLanguage.English
        ? expanded ? "Hide insights" : "Show insights"
        : expanded ? "הסתר תובנות" : "הצג תובנות";
    public static string SalesInsightsBasedOn(int count) => Language == AppLanguage.English
        ? $"Based on {count} sales" : $"מבוסס על {count} מכירות";
    public static string SalesInsightsRowValue(int count, int total) =>
        $"{AppLayout.FixedText(count)} · {AppLayout.FixedText(total == 0 ? 0 : Math.Round(100.0 * count / total))}%";
    public static string NewSaleType => Language == AppLanguage.English ? "Add sale type" : "הוסף סוג מכירה";
    public static string NewConduct => Language == AppLanguage.English ? "New conduct" : "פעולה חדשה";
    public static string SaleTypeName => Language == AppLanguage.English ? "Sale type name" : "שם סוג המכירה";
    public static string ConductName => Language == AppLanguage.English ? "Conduct name" : "שם הפעולה";
    public static string ChooseSaleType => Language == AppLanguage.English ? "Choose at least one sale type." : "יש לבחור לפחות סוג מכירה אחד.";
    public static string SaleClientRequired => Language == AppLanguage.English
        ? "Enter a client number." : "יש להזין מספר לקוח.";
    public static string SaleSelections(int types, int conducts) => Language == AppLanguage.English
        ? $"Sale types: {types}; conducts: {conducts}" : $"סוגי מכירה: {types}; פעולות: {conducts}";
    public static string SalesCount(int count) => Language == AppLanguage.English
        ? $"Sales: {count}" : $"מכירות: {count}";
    public static string DeleteSaleConfirm => Language == AppLanguage.English
        ? "Delete this sale?" : "למחוק את המכירה הזאת?";
    public static string PreviousMonth => Language == AppLanguage.English ? "‹" : "‹";
    public static string NextMonth => Language == AppLanguage.English ? "›" : "›";
    public static string CurrentMonth => Language == AppLanguage.English ? "Current month" : "החודש הנוכחי";
    public static string SaleMigrationResult(int conducts, int archives) => Language == AppLanguage.English
        ? $"Imported {conducts} conducts and linked {archives} sold archives."
        : $"יובאו {conducts} פעולות וקושרו {archives} ארכיונים של מכירות.";
    public static string DeleteSaleTypeMessage(string name, int count) => Language == AppLanguage.English
        ? $"Delete {name}? Used by {count} sales. The type will be removed from those sales."
        : $"למחוק את {name}? הסוג משויך ל־{count} מכירות ויוסר מהן.";
    public static string DeleteConductMessage(string name, int count) => Language == AppLanguage.English
        ? $"Delete {name}? Used by {count} sales. The conduct will be removed from those sales."
        : $"למחוק את {name}? הפעולה משויכת ל־{count} מכירות ותוסר מהן.";
    public static string SaleName => Language == AppLanguage.English ? "Name" : "שם";
    public static string SaleNameRequired => Language == AppLanguage.English
        ? "Enter a name." : "יש להזין שם.";
    public static string SaleDetail => Language == AppLanguage.English ? "Sale details" : "פרטי מכירה";
    public static string SaleStatus => Language == AppLanguage.English ? "Status" : "מצב";
    public static string Connected => Language == AppLanguage.English ? "Connected" : "נוצר קשר";
    public static string NotConnected => Language == AppLanguage.English ? "Not connected" : "לא נוצר קשר";
    public static string ConnectedDate => Language == AppLanguage.English ? "Connected date" : "תאריך יצירת קשר";
    public static string MarkConnected => Language == AppLanguage.English ? "Mark connected" : "סמן שנוצר קשר";
    public static string MarkNotConnected => Language == AppLanguage.English ? "Mark not connected" : "סמן שלא נוצר קשר";
    public static string ConnectedQuick => Language == AppLanguage.English ? "Connected ✓" : "נוצר קשר ✓";
    public static string ConnectedSales => Language == AppLanguage.English
        ? "Sales connected" : "מכירות שנוצר איתן קשר";
    public static string ConnectedSalesTabCount(int count) => Language == AppLanguage.English
        ? $"Connected ({AppLayout.FixedText(count)})"
        : $"נוצר קשר ({AppLayout.FixedText(count)})";
    public static string NotConnectedYetCount(int count) => Language == AppLanguage.English
        ? $"Not connected yet ({count})" : $"עדיין לא נוצר קשר ({count})";
    public static string SalesSearchPlaceholder => Language == AppLanguage.English
        ? "Search name, phone, client number, title, notes, sale type or conduct"
        : "חיפוש שם, טלפון, מספר לקוח, כותרת, הערות, סוג מכירה או פעולה";
    public static string SalesSearchClear => Language == AppLanguage.English
        ? "Clear sales search" : "נקה חיפוש מכירות";
    public static string SalesSearchClearGlyph => "✕";
    public static string SalesAllMonths => Language == AppLanguage.English
        ? "All months" : "כל החודשים";
    public static string SaleSearchDates(DateTime saleDate, DateTime? connectedDate)
    {
        string date = AppLayout.FixedText(saleDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        if (!connectedDate.HasValue) return $"{SaleDate}: {date}";
        string connected = AppLayout.FixedText(connectedDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        return $"{SaleDate}: {date} · {ConnectedDate}: {connected}";
    }
    public static string MonthBreakdown => Language == AppLanguage.English
        ? "Month breakdown" : "פירוט החודש";
    public static string NoSaleType => Language == AppLanguage.English ? "No type" : "ללא סוג";
    public static string SaleTypeAddTab => Language == AppLanguage.English ? "＋" : "＋";
    public static string SaleTypeTab(string name, int count) =>
        $"{name} ({AppLayout.FixedText(count)})";
    public static string BackupReason(string reason) => reason switch
    {
        "auto" => Language == AppLanguage.English ? "Automatic" : "אוטומטי",
        "login" => Login,
        "logout" => Logout,
        "manual" => Language == AppLanguage.English ? "Manual" : "ידני",
        _ => Language == AppLanguage.English ? "Unknown" : "לא ידוע"
    };
    public static string SalesGameTitle => Language == AppLanguage.English ? "Describe my sales game" : "תיאור משחק המכירות שלי";
    public static string SalesGameInterviewHeading => Language == AppLanguage.English ? "Interview" : "ראיון";
    public static string SalesGameNewInterview => Language == AppLanguage.English ? "New interview" : "ראיון חדש";
    public static string SalesGameRecommendationsHeading => Language == AppLanguage.English ? "Recommendations" : "המלצות";
    public static string SalesGameNoRecommendations => Language == AppLanguage.English ? "No recommendations yet" : "אין עדיין המלצות";
    public static string SalesGameInterviewStatus(DateTime date, int count, bool hasTranscript,
        bool extracted, bool latest)
    {
        string state = Language == AppLanguage.English
            ? extracted ? "points extracted" : hasTranscript ? "conversation saved" : "waiting for conversation"
            : extracted ? "הנקודות חולצו" : hasTranscript ? "השיחה נשמרה" : "ממתין לשיחה";
        return Language == AppLanguage.English
            ? $"{(latest ? "Last" : "Selected")} interview {date:dd/MM HH:mm} · {count} questions · {state}"
            : $"ראיון {(latest ? "אחרון" : "נבחר")} {date:dd/MM HH:mm} · {count} שאלות · {state}";
    }
    public static string SalesGamePriorityBadge(int priority) => $"P{priority}";
    public static string SalesGameCategoryText(string category, string text) =>
        string.IsNullOrWhiteSpace(category) ? text : $"{category}: {text}";
    public static string SalesGameStart => Language == AppLanguage.English ? "Start interview" : "התחלת ראיון";
    public static string SalesGameQuestions => Language == AppLanguage.English ? "Number of questions (1–50)" : "מספר שאלות (1–50)";
    public static string SalesGameQuestionError => Language == AppLanguage.English ? "Enter a whole number from 1 to 50." : "יש להזין מספר שלם מ־1 עד 50.";
    public static string SalesGameFocusOptional => Language == AppLanguage.English ? "Optional focus" : "נושא להתמקדות (רשות)";
    public static string SalesGameCopyInterview => Language == AppLanguage.English ? "Copy interview prompt" : "העתקת הנחיות הראיון";
    public static string SalesGamePasteConversation => Language == AppLanguage.English ? "Paste conversation" : "הדבקת השיחה";
    public static string SalesGameReplaceConversation => Language == AppLanguage.English ? "Replace conversation" : "החלפת השיחה";
    public static string SalesGameCopyExtraction => Language == AppLanguage.English ? "Copy extraction prompt" : "העתקת הנחיות החילוץ";
    public static string SalesGamePasteExtraction => Language == AppLanguage.English ? "Paste extraction result" : "הדבקת תוצאת החילוץ";
    public static string SalesGameHistory => Language == AppLanguage.English ? "Interview history" : "היסטוריית ראיונות";
    public static string SalesGamePoints => Language == AppLanguage.English ? "Sales-game points" : "נקודות משחק המכירות";
    public static string SalesGameNewPoint => Language == AppLanguage.English ? "Add point" : "הוספת נקודה";
    public static string SalesGameEditPoint => Language == AppLanguage.English ? "Edit point" : "עריכת נקודה";
    public static string SalesGamePointText => Language == AppLanguage.English ? "Point text" : "טקסט הנקודה";
    public static string SalesGameCategory => Language == AppLanguage.English ? "Category" : "קטגוריה";
    public static string SalesGamePriority => Language == AppLanguage.English ? "Priority (1–5)" : "עדיפות (1–5)";
    public static string SalesGameArchivePoint => Language == AppLanguage.English ? "Archive point" : "ארכוב נקודה";
    public static string SalesGameRestorePoint => Language == AppLanguage.English ? "Restore point" : "שחזור נקודה";
    public static string SalesGameShowArchived => Language == AppLanguage.English ? "Show archived points" : "הצגת נקודות בארכיון";
    public static string SalesGameDeleteInterview => Language == AppLanguage.English ? "Delete interview" : "מחיקת ראיון";
    public static string SalesGameDeleteOnly => Language == AppLanguage.English ? "Delete interview only" : "מחיקת הראיון בלבד";
    public static string SalesGameDeleteWithPoints => Language == AppLanguage.English ? "Delete interview and its points" : "מחיקת הראיון והנקודות שלו";
    public static string SalesGameReview => Language == AppLanguage.English ? "Review extraction" : "בדיקת החילוץ";
    public static string SalesGameReviewTitle => Language == AppLanguage.English ? "Review extracted points" : "בדיקת נקודות שחולצו";
    public static string SalesGameApplySelected => Language == AppLanguage.English ? "Apply selected" : "החלת הנבחרים";
    public static string SalesGameNoChanges => Language == AppLanguage.English ? "No recognized changes." : "לא נמצאו שינויים מזוהים.";
    public static string SalesGameNoSelectedChanges => Language == AppLanguage.English
        ? "Select at least one change to apply." : "יש לבחור שינוי אחד לפחות להחלה.";
    public static string SalesGameExtractionError(string reason) => Language == AppLanguage.English
        ? $"Extraction failed: {reason}" : $"החילוץ נכשל: {reason}";
    public static string SalesGameAdded => Language == AppLanguage.English ? "Add points" : "הוספת נקודות";
    public static string SalesGameReprioritized => Language == AppLanguage.English ? "Priority changes" : "שינויי עדיפות";
    public static string SalesGameArchived => Language == AppLanguage.English ? "Archive points" : "ארכוב נקודות";
    public static string SalesGameUpdated => Language == AppLanguage.English ? "Replace points" : "החלפת נקודות";
    public static string SalesGameAddReview(int priority, string category, string text) => Language == AppLanguage.English
        ? $"Add · Priority {priority} · {category}: {text}"
        : $"הוספה · עדיפות {priority} · {category}: {text}";
    public static string SalesGamePriorityReview(string text, int oldPriority, int newPriority) => Language == AppLanguage.English
        ? $"Priority · {text}: {oldPriority} → {newPriority}"
        : $"עדיפות · {text}: {oldPriority} ← {newPriority}";
    public static string SalesGameArchiveReview(string text, string reason) => Language == AppLanguage.English
        ? $"Archive · {text} · Reason: {reason}"
        : $"ארכוב · {text} · סיבה: {reason}";
    public static string SalesGameUpdateReview(string text, string replacement) => Language == AppLanguage.English
        ? $"Update · {text} → {replacement}"
        : $"עדכון · {text} ← {replacement}";
    public static string SalesGameExport => Language == AppLanguage.English ? "Copy recommendation package" : "העתקת חבילת המלצות";
    public static string SalesGameIncludePersonal => Language == AppLanguage.English ? "Include personal lead details" : "לכלול פרטים אישיים של לידים";
    public static string SalesGameExportPreview => Language == AppLanguage.English ? "Review exact package before copying" : "בדיקת החבילה המדויקת לפני ההעתקה";
    public static string SalesGameImport => Language == AppLanguage.English ? "Import recommendations" : "ייבוא המלצות";
    public static string SalesGameImportPreview => Language == AppLanguage.English ? "Review recommendations" : "בדיקת המלצות";
    public static string SalesGameAccept => Language == AppLanguage.English ? "Accept recommendations" : "קבלת ההמלצות";
    public static string SalesGameCommands => Language == AppLanguage.English ? "Preview setup commands" : "תצוגה מקדימה של פקודות הגדרה";
    public static string SalesGameCurrent(string date) => Language == AppLanguage.English ? $"Current recommendations: {date}" : $"המלצות נוכחיות: {date}";
    public static string SalesGameLeadScore(int score, string reason) => Language == AppLanguage.English ? $"LLM suggestion: {score}/100 · {reason}" : $"הצעת מודל השפה: {score}/100 · {reason}";
    public static string SalesGameSortPriority => Language == AppLanguage.English ? "LLM priority" : "עדיפות מודל השפה";
    public static string SalesGameSortCurrent => Language == AppLanguage.English ? "Current order" : "הסדר הנוכחי";
    public static string SalesGameFocusHeading => Language == AppLanguage.English ? "Focus" : "מיקוד";
    public static string SalesGameDismiss => Language == AppLanguage.English ? "Dismiss" : "הסרה";
    public static string SalesGameInvalidSchema => Language == AppLanguage.English ? "Expected specter_sales_game_v1 JSON." : "נדרש JSON מסוג specter_sales_game_v1.";
    public static string SalesGameUnknownExport => Language == AppLanguage.English ? "Export ID was not found on this account." : "מזהה הייצוא לא נמצא בחשבון זה.";
    public static string SalesGameOlderExport => Language == AppLanguage.English ? "These recommendations are older than the current set." : "המלצות אלה ישנות מההמלצות הנוכחיות.";
    public static string SalesGameInvalidPriority => Language == AppLanguage.English ? "A lead ID, score or reason is invalid or duplicated." : "מזהה ליד, ציון או סיבה אינם תקינים או כפולים.";
    public static string SalesGameInvalidFocus => Language == AppLanguage.English ? "A focus title or reason is missing or too long." : "כותרת או סיבה של פריט מיקוד חסרה או ארוכה מדי.";
    public static string SalesGameInvalidCommands => Language == AppLanguage.English ? "Setup commands must be a JSON array." : "פקודות ההגדרה חייבות להיות מערך JSON.";
    public static string SalesGameInvalidJsonShape => Language == AppLanguage.English ? "The JSON is missing a required field or has the wrong field type." : "חסר שדה נדרש ב־JSON או שסוג השדה שגוי.";
    public static string SalesGameSaveFailed => Language == AppLanguage.English ? "The recommendations could not be saved." : "לא ניתן היה לשמור את ההמלצות.";
    public static string SalesGameDuplicate(string name, int index) => Language == AppLanguage.English
        ? $"Duplicate {name}[{index}]; using the first value" : $"{name}[{index}] מופיע פעמיים; הערך הראשון נבחר";
    public static string SalesGameMissingPriority(int index) => Language == AppLanguage.English
        ? $"Point {index} has no addPriority[{index}]; using priority 3" : $"לנקודה {index} אין addPriority[{index}]; העדיפות היא 3";
    public static string SalesGameUnmatched(string name, int index) => Language == AppLanguage.English
        ? $"{name}[{index}] has no matching addPoint[{index}]" : $"אין addPoint[{index}] תואם ל־{name}[{index}]";
    public static string SalesGameSkippedUnknownPoints(int count) => Language == AppLanguage.English
        ? $"Skipped {count} changes to unavailable points." : $"דולגו {count} שינויים בנקודות שאינן זמינות.";
    public static string SalesGameImportError(string reason) => Language == AppLanguage.English ? $"The recommendation import was rejected: {reason}" : $"ייבוא ההמלצות נדחה: {reason}";
    public static string SalesGameCopied => Language == AppLanguage.English ? "Copied to clipboard" : "הועתק ללוח";
    public static string SalesGameNoInterview => Language == AppLanguage.English ? "Start an interview or open one from history." : "התחל ראיון או פתח ראיון מההיסטוריה.";
    public static string SalesGameNoTranscript => Language == AppLanguage.English ? "Paste the conversation first." : "יש להדביק תחילה את השיחה.";
    public static string SalesGameNoPoints => Language == AppLanguage.English ? "No points yet." : "אין עדיין נקודות.";
    public static string SalesGameWarnings => Language == AppLanguage.English ? "Warnings and skipped lines" : "אזהרות ושורות שדולגו";
    public static string SalesGameNoSuggestions => Language == AppLanguage.English ? "No lead priorities or focus items were proposed." : "לא הוצעו עדיפויות ללידים או פריטי מיקוד.";
    public static string SalesGameInterviewRow(DateTime date, int count) => Language == AppLanguage.English
        ? $"{date:dd/MM/yyyy HH:mm} · {count} questions" : $"{date:dd/MM/yyyy HH:mm} · {count} שאלות";
    public static string SalesGamePointRow(int priority, string category, string text) => Language == AppLanguage.English
        ? $"P{priority} · {category} · {text}" : $"עדיפות {priority} · {category} · {text}";
    public static string SalesGameLeadId(int id) => Language == AppLanguage.English ? $"Lead #{id}" : $"ליד מס׳ {id}";
    public static string SalesGamePointId(int id) => Language == AppLanguage.English ? $"Point #{id}" : $"נקודה מס׳ {id}";
    public static string SalesGamePointSetup(int id, int priority, string category, bool archived, string text) =>
        Language == AppLanguage.English
            ? $"- {id}: priority {priority}, {category}, {(archived ? "archived" : "active")}, {text}"
            : $"- {id}: עדיפות {priority}, {category}, {(archived ? "בארכיון" : "פעילה")}, {text}";
}
