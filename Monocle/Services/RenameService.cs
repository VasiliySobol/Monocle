using System.IO;
using System.IO.Compression;
using Microsoft.VisualBasic.FileIO;
using Monocle.Models;

namespace Monocle.Services;

public static class RenameService
{
    private const string PdfExtension = ReceiptSourceService.PdfExtension;
    private const char InvalidCharReplacement = '_';

    private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

    public static List<RenameEntry> GetRenameEntries(string inputPath)
    {
        var entries = ReceiptSourceService.Read(inputPath).Select(CreateRenameEntry).ToList();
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
    public static RenameResult Rename(string inputPath, RenameOptions options, IReadOnlyCollection<RenameEntry> entries)
    {
        var targetDirectory = GetTargetDirectory(options, entries);
        Directory.CreateDirectory(targetDirectory);

        var (renamedCount, hasOtherFiles) = ReceiptSourceService.IsArchive(inputPath)
            ? WriteFromArchive(inputPath, entries, targetDirectory)
            : (WriteSinglePdf(inputPath, entries, targetDirectory), false);

        // Keep the source if some PDFs were not renamed or it has other files, otherwise they would be lost.
        var canDeleteSource = options.DeleteSource && renamedCount == entries.Count && !hasOtherFiles;
        var sourceDeleted = canDeleteSource && TryDeleteSource(inputPath);

        return new RenameResult
        {
            RenamedCount = renamedCount,
            TotalCount = entries.Count,
            SourceDeleted = sourceDeleted,
            SourceHasOtherFiles = hasOtherFiles,
            TargetDirectory = targetDirectory
        };
    }

    private static string GetTargetDirectory(RenameOptions options, IEnumerable<RenameEntry> entries)
    {
        if (!options.CreateSubfolder)
        {
            return options.OutputPath;
        }

        var commonPeriod = ReceiptPeriodService.GetCommonPeriod(entries);
        var subfolderName = NamingPatternService.GetSubfolderName(options.NamingPattern, commonPeriod, options.FallbackPeriod);

        return Path.Combine(options.OutputPath, subfolderName);
    }

    // Entries are matched by their full path inside the archive, so equally named PDFs in different folders
    // do not overwrite each other.
    private static (int RenamedCount, bool HasOtherFiles) WriteFromArchive(string archivePath,
        IEnumerable<RenameEntry> entries, string targetDirectory)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        var renamedCount = 0;

        foreach (var entry in entries.Where(IsRecognized))
        {
            var zipEntry = archive.GetEntry(entry.OldName);

            if (zipEntry == null)
            {
                continue;
            }

            zipEntry.ExtractToFile(GetTargetPath(targetDirectory, entry));
            renamedCount++;
        }

        // Folder entries have an empty Name.
        var hasOtherFiles = archive.Entries.Any(entry =>
            !string.IsNullOrEmpty(entry.Name) && !ReceiptSourceService.IsPdf(entry.FullName));

        return (renamedCount, hasOtherFiles);
    }

    private static int WriteSinglePdf(string pdfPath, IEnumerable<RenameEntry> entries, string targetDirectory)
    {
        var entry = entries.FirstOrDefault(IsRecognized);

        if (entry == null)
        {
            return 0;
        }

        File.Copy(pdfPath, GetTargetPath(targetDirectory, entry));

        return 1;
    }

    // Only recognized receipts get a new name.
    private static bool IsRecognized(RenameEntry entry)
    {
        return !string.IsNullOrWhiteSpace(entry.NewName);
    }

    private static string GetTargetPath(string targetDirectory, RenameEntry entry)
    {
        return GetUniquePath(targetDirectory, ToSafeFileName(entry.NewName));
    }

    private static bool TryDeleteSource(string inputPath)
    {
        // The user may cancel the shell's error dialog, so check that the file is actually gone.
        FileSystem.DeleteFile(inputPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.DoNothing);

        return !File.Exists(inputPath);
    }

    private static string ToSafeFileName(string name)
    {
        var safeName = string.Concat(name.Trim().Select(c => InvalidFileNameChars.Contains(c) ? InvalidCharReplacement : c));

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
