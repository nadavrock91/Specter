using SQLite;

namespace Specter.Models;

[Table("shift_checklist_completions")]
public class ShiftChecklistCompletion
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Section { get; set; } = "";
    public string LocalDate { get; set; } = "";
}
