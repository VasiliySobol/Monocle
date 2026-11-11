namespace RapidPdfReceiptOrganizer.Models;

public class RenameResult
{
    public int RenamedCount { get; set; }
    public int TotalCount { get; set; }
    public bool SourceDeleted { get; set; }
    public string TargetDirectory { get; set; } = string.Empty;
}
