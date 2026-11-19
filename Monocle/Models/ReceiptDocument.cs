namespace Monocle.Models;

public class ReceiptDocument
{
    public string Name { get; set; } = string.Empty;

    // Null when the PDF cannot be read.
    public string? Text { get; set; }
}
