namespace RapidPdfReceiptOrganizer.Models;

public class FileObjectModel
{
    public string FilePath { get; set; } = string.Empty;
    public List<RenameEntry> PdfEntries { get; set; } = new List<RenameEntry>();
}