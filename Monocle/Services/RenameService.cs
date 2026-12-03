using System.IO;
using System.IO.Compression;
using Microsoft.VisualBasic.FileIO;
using Monocle.Models;

namespace Monocle.Services;

public static class RenameService
{
    private const string PdfExtension = ReceiptSourceService.PdfExtension;

    public static List<RenameEntry> GetRenameEntries(string input)
    {
        var entries = ReceiptSourceService.Read(input).Select(CreateRenameEntry).ToList();
        ReceiptPeriodService.FillMissingPeriods(entries);

        return entries;
    }

    private static RenameEntry CreateRenameEntry(ReceiptDocument receipt)
    {
        if (receipt.Text == null)
        {
            return new RenameEntry { OldName = receipt.Name };
        }

        var serviceName = ServiceRecognitionService.Recognize(receipt.Text);

        return new RenameEntry
        {
            OldName = receipt.Name,
            NewName = serviceName == null ? string.Empty : serviceName + PdfExtension,
            Period = ReceiptPeriodService.Parse(receipt.Text)
        };
    }

    // TotalCount is the number of receipts shown in the preview, not what ended up on disk,
    // so a receipt lost on the way keeps the source from being deleted.
    public static RenameResult Rename(string inputPath, string outputPath, bool deleteSource, bool createSubfolder,
        string namingPattern, DateOnly fallbackPeriod, IReadOnlyCollection<RenameEntry> entries)
    {
        var targetDirectory = createSubfolder
            ? Path.Combine(outputPath, NamingPatternService.GetSubfolderName(namingPattern,
                ReceiptPeriodService.GetCommonPeriod(entries), fallbackPeriod))
            : outputPath;
        Directory.CreateDirectory(targetDirectory);

        var (renamedCount, hasOtherFiles) = ReceiptSourceService.IsArchive(inputPath)
            ? WriteFromArchive(inputPath, entries, targetDirectory)
            : (WriteSinglePdf(inputPath, entries, targetDirectory), false);

        var sourceDeleted = TryDeleteSource(inputPath, deleteSource && !hasOtherFiles, renamedCount, entries.Count);

        return new RenameResult
        {
            RenamedCount = renamedCount,
            TotalCount = entries.Count,
            SourceDeleted = sourceDeleted,
            SourceHasOtherFiles = hasOtherFiles,
            TargetDirectory = targetDirectory
        };
    }

    // Entries are matched by their full path inside the archive, so equally named PDFs in different folders
    // do not overwrite each other.
    private static (int RenamedCount, bool HasOtherFiles) WriteFromArchive(string archivePath,
        IEnumerable<RenameEntry> entries, string targetDirectory)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        var renamedCount = 0;

        foreach (var entry in entries.Where(entry => !string.IsNullOrWhiteSpace(entry.NewName)))
        {
            var zipEntry = archive.GetEntry(entry.OldName);

            if (zipEntry == null)
            {
                continue;
            }

            zipEntry.ExtractToFile(GetUniquePath(targetDirectory, ToSafeFileName(entry.NewName)));
            renamedCount++;
        }

        // Folder entries have an empty Name.
        var hasOtherFiles = archive.Entries.Any(entry =>
            !string.IsNullOrEmpty(entry.Name) && !ReceiptSourceService.IsPdf(entry.FullName));

        return (renamedCount, hasOtherFiles);
    }

    private static int WriteSinglePdf(string pdfPath, IEnumerable<RenameEntry> entries, string targetDirectory)
    {
        var entry = entries.FirstOrDefault(entry => !string.IsNullOrWhiteSpace(entry.NewName));

        if (entry == null)
        {
            return 0;
        }

        File.Copy(pdfPath, GetUniquePath(targetDirectory, ToSafeFileName(entry.NewName)));

        return 1;
    }

    // Keep the source if some PDFs were not renamed, otherwise they would be lost.
    private static bool TryDeleteSource(string inputPath, bool deleteSource, int renamedCount, int totalCount)
    {
        if (!deleteSource || renamedCount != totalCount)
        {
            return false;
        }

        // The user may cancel the shell's error dialog, so check that the file is actually gone.
        FileSystem.DeleteFile(inputPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.DoNothing);

        return !File.Exists(inputPath);
    }

    private static string ToSafeFileName(string name)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var safeName = string.Concat(name.Trim().Select(c => invalidChars.Contains(c) ? '_' : c));

        return safeName.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase) ? safeName : safeName + PdfExtension;
    }

    private static string GetUniquePath(string directory, string fileName)
    {
        var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var path = Path.Combine(directory, fileName);

        for (var index = 2; File.Exists(path); index++)
        {
            path = Path.Combine(directory, $"{nameWithoutExtension} ({index}){extension}");
        }

        return path;
    }
}
