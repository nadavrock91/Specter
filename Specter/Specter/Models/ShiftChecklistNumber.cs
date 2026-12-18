using SQLite;

namespace Specter.Models;

[Table("shift_checklist_numbers")]
public class ShiftChecklistNumber
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int ChecklistItemId { get; set; }
    public string Username { get; set; } = "";
    public string LocalDate { get; set; } = "";
    public int Value { get; set; }
}
