using SQLite;

namespace Specter.Models;

[Table("shift_checklist_checks")]
public class ShiftChecklistCheck
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int ChecklistItemId { get; set; }
    public string Username { get; set; } = "";
    public string LocalDate { get; set; } = "";
}
