namespace Monocle.Models;

public class RenameEntry
{
    public string OldName { get; set; } = string.Empty;
    public string NewName { get; set; } = string.Empty;
    public DateOnly? Period { get; set; }
}