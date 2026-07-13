using System.IO;
using System.IO.Compression;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace RapidPdfReceiptOrganizer.Services;

public class RenameService
{
    private const string ZipExtension = ".zip";
    private const string PdfExtension = ".pdf";

    public static List<string> GetPdfEntries(string input)
    {
        if (!IsValidPath(input))
        {
            return new List<string>();
        }

        switch (Path.GetExtension(input).ToLowerInvariant())
        {
            case ZipExtension:
            {
                using (var archive = ZipFile.OpenRead(input))
                {
                    return archive.Entries
                        .Where(e => e.FullName.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase))
                        .Select(e => Path.GetFileName(e.FullName))
                        .ToList();
                }
            }
            case PdfExtension:
            {
                return new List<string> { Path.GetFileName(input) };
            }
            default:
            {
                return new List<string>();
            }
        }
    }

    private static bool IsValidPath(string inputPath)
    {
        if (string.IsNullOrWhiteSpace(inputPath) || !File.Exists(inputPath))
        {
            return false;
        }

        var fileExtension = Path.GetExtension(inputPath);

        return fileExtension.Equals(ZipExtension, StringComparison.OrdinalIgnoreCase) ||
               fileExtension.Equals(PdfExtension, StringComparison.OrdinalIgnoreCase);
    }

    public void Extract(string input, string output)
    {
        using var archive = ZipFile.OpenRead(input);

        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var fileName = Path.GetFileName(entry.FullName);
            var destination = Path.Combine(output, fileName);

            entry.ExtractToFile(destination, overwrite: true);
        }
    }

    public static List<Page> ParsePdf(string input)
    {
        using var document = PdfDocument.Open(input);

        return document.GetPages().ToList();
    }

    public static string GetPreview(string input)
    {
        return input;
    }

    public void Rename(string inputPath, string outputPath, bool deleteSource, bool createSubfolder)
    {
    }
}