using System.IO;
using System.IO.Compression;

namespace RapidPdfReceiptOrganizer.Services;

public class RenameService
{
    public List<string> Extract(string path, string output)
    {
        var extractedNames = new List<string>();

        using var archive = ZipFile.OpenRead(path);

        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var fileName = Path.GetFileName(entry.FullName);
            var destination = Path.Combine(output, fileName);
            
            entry.ExtractToFile(destination, overwrite: true);
            extractedNames.Add(fileName);
        }

        return extractedNames;
    }

    public void Rename(string inputPath, string outputPath, bool deleteSource, bool createSubfolder)
    {
    }
}