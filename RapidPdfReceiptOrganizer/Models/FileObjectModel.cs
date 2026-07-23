namespace RapidPdfReceiptOrganizer.Models;

public class FileObjectModel
{
    public string FilePath { get; set; } = string.Empty;
    public List<string> PdfEntries { get; set; } = new List<string>();
}