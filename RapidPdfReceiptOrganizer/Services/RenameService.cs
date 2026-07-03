using System.IO;
using System.IO.Compression;

namespace RapidPdfReceiptOrganizer.Services;

public enum SupportedExtension
{
    Zip,
    Pdf
}

public class RenameService
{
    private static readonly Dictionary<SupportedExtension, string> Extensions = new()
    {
        { SupportedExtension.Zip, ".zip" },
        { SupportedExtension.Pdf, ".pdf" }
    };

    public static List<string> GetPdfEntries(string input)
    {
        if (!IsValidPath(input))
        {
            return new List<string>();
        }

        switch (Path.GetExtension(input).ToLowerInvariant())
        {
            case ".zip":
            {
                using (var archive = ZipFile.OpenRead(input))
                {
                    return archive.Entries
                        .Where(e => e.FullName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                        .Select(e => Path.GetFileName(e.FullName))
                        .ToList();
                }
            }
            case ".pdf":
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

        return Extensions.Values.Any(e => e.Equals(fileExtension, StringComparison.OrdinalIgnoreCase));
    }

    public void Extract(string input, string output)
    {
        using var archive = ZipFile.OpenRead(input);

        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var fileName = Path.GetFileName(entry.FullName);
            var destination = Path.Combine(output, fileName);

            entry.ExtractToFile(destination, overwrite: true);
        }
    }

    public void Rename(string inputPath, string outputPath, bool deleteSource, bool createSubfolder)
    {
    }
}