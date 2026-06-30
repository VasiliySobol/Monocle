using System.IO;
using System.IO.Compression;

namespace RapidPdfReceiptOrganizer.Services;

public class RenameService
{
    public static List<string> GetPdfEntries(string input)
    {
        if (string.IsNullOrWhiteSpace(input) ||
            !File.Exists(input) ||
            !Path.GetExtension(input).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            return [];

        using var archive = ZipFile.OpenRead(input);

        return archive.Entries
            .Where(e => e.FullName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            .Select(e => Path.GetFileName(e.FullName))
            .ToList();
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