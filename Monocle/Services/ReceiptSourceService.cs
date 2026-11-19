using System.IO;
using System.IO.Compression;
using Monocle.Models;
using UglyToad.PdfPig;

namespace Monocle.Services;

public static class ReceiptSourceService
{
    public const string ZipExtension = ".zip";
    public const string PdfExtension = ".pdf";

    public static bool IsSupported(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }

        return IsArchive(path) || IsPdf(path);
    }

    public static bool IsArchive(string path)
    {
        return Path.GetExtension(path).Equals(ZipExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPdf(string path)
    {
        return Path.GetExtension(path).Equals(PdfExtension, StringComparison.OrdinalIgnoreCase);
    }

    // A single PDF, or every PDF inside a ZIP archive.
    public static List<ReceiptDocument> Read(string path)
    {
        if (!IsSupported(path))
        {
            return [];
        }

        return IsArchive(path) ? ReadArchive(path) : [ReadPdf(path)];
    }

    private static ReceiptDocument ReadPdf(string path)
    {
        return new ReceiptDocument { Name = path, Text = TryReadText(() => File.OpenRead(path)) };
    }

    // An unreadable PDF does not stop the others, only an unreadable archive gives no receipts at all.
    private static List<ReceiptDocument> ReadArchive(string archivePath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(archivePath);

            return archive.Entries
                .Where(entry => IsPdf(entry.FullName))
                .Select(entry => new ReceiptDocument
                {
                    Name = entry.FullName,
                    Text = TryReadText(() => OpenSeekable(entry))
                })
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    private static string? TryReadText(Func<Stream> openStream)
    {
        try
        {
            using var stream = openStream();
            using var document = PdfDocument.Open(stream);

            return string.Join("\n", document.GetPages().Select(page => page.Text));
        }
        catch
        {
            return null;
        }
    }

    // PdfPig needs a seekable stream, a ZIP entry stream is not one.
    private static MemoryStream OpenSeekable(ZipArchiveEntry entry)
    {
        using var entryStream = entry.Open();
        var buffer = new MemoryStream();
        entryStream.CopyTo(buffer);
        buffer.Position = 0;

        return buffer;
    }
}
