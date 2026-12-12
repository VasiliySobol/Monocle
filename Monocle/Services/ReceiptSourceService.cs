using System.IO;
using System.IO.Compression;
using Monocle.Models;
using UglyToad.PdfPig;

namespace Monocle.Services;

public static class ReceiptSourceService
{
    public const string PdfExtension = ".pdf";
    public const string ZipExtension = ".zip";

    private const string PageSeparator = "\n";

    // Checks that the path points to an existing PDF or ZIP file.
    public static bool IsSupported(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }

        return IsArchive(path) || IsPdf(path);
    }

    // Checks whether the path has the ZIP extension.
    public static bool IsArchive(string path)
    {
        return HasExtension(path, ZipExtension);
    }

    // Checks whether the path has the PDF extension.
    public static bool IsPdf(string path)
    {
        return HasExtension(path, PdfExtension);
    }

    // Compares the path extension with the given one, ignoring case.
    private static bool HasExtension(string path, string extension)
    {
        return Path.GetExtension(path).Equals(extension, StringComparison.OrdinalIgnoreCase);
    }

    // Reads the receipts from a single PDF, or from every PDF inside a ZIP archive.
    public static IReadOnlyList<ReceiptDocument> Read(string path)
    {
        if (!IsSupported(path))
        {
            return [];
        }

        return IsArchive(path) ? ReadArchive(path) : [ReadPdf(path)];
    }

    // Reads a single PDF file from disk as a receipt.
    private static ReceiptDocument ReadPdf(string path)
    {
        return new ReceiptDocument { Name = path, Text = TryReadText(() => File.OpenRead(path)) };
    }

    // Reads every PDF in the archive, an unreadable PDF does not stop the others.
    private static IReadOnlyList<ReceiptDocument> ReadArchive(string archivePath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(archivePath);

            return
            [
                .. archive.Entries
                    .Where(entry => IsPdf(entry.FullName))
                    .Select(entry => new ReceiptDocument
                    {
                        Name = entry.FullName,
                        Text = TryReadText(() => OpenSeekable(entry))
                    })
            ];
        }
        catch
        {
            return [];
        }
    }

    // Extracts the text of all PDF pages, or returns null when the PDF cannot be read.
    private static string? TryReadText(Func<Stream> openStream)
    {
        try
        {
            using var stream = openStream();
            using var document = PdfDocument.Open(stream);

            return string.Join(PageSeparator, document.GetPages().Select(page => page.Text));
        }
        catch
        {
            return null;
        }
    }

    // Copies a ZIP entry into memory, as PdfPig needs a seekable stream and an entry stream is not one.
    private static MemoryStream OpenSeekable(ZipArchiveEntry entry)
    {
        using var entryStream = entry.Open();
        var buffer = new MemoryStream();
        entryStream.CopyTo(buffer);
        buffer.Position = 0;

        return buffer;
    }
}
