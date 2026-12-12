namespace Monocle.Models;

public class RenameOptions
{
    public string OutputPath { get; set; } = string.Empty;
    public bool DeleteSource { get; set; }
    public bool CreateSubfolder { get; set; }
    public string NamingPattern { get; set; } = string.Empty;
    public DateOnly FallbackPeriod { get; set; }
}
