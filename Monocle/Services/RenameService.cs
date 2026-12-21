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

    // Reads the receipts and builds the rename preview: new names and periods. In the app the rules come from
    // the user's file; they are read only for receipts, so typing a path does not report a broken file at every key.
    public static List<RenameEntry> GetRenameEntries(string inputPath, Func<IReadOnlyList<ServiceRule>> readRules)
    {
        var receipts = ReceiptSourceService.Read(inputPath);
        var rules = receipts.Count == 0 ? [] : readRules();
        var entries = receipts.Select(receipt => CreateRenameEntry(receipt, rules)).ToList();
        ReceiptPeriodService.FillMissingPeriods(entries);

        return entries;
    }

    // Builds a rename entry from the service and period recognized in a single receipt.
    private static RenameEntry CreateRenameEntry(ReceiptDocument receipt, IReadOnlyList<ServiceRule> rules)
    {
        if (receipt.Text == null)
        {
            return new RenameEntry { OldName = receipt.Name };
        }

        var serviceName = ServiceRecognitionService.Recognize(receipt.Text, rules);

        return new RenameEntry
        {
            OldName = receipt.Name,
            NewName = serviceName == null ? string.Empty : serviceName + PdfExtension,
            Period = ReceiptPeriodService.Parse(receipt.Text)
        };
    }

    // Writes the recognized receipts under their new names and deletes the source when it is safe.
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

        // TotalCount is the number of receipts shown in the preview, not what ended up on disk,
        // so a receipt lost on the way keeps the source from being deleted.
        return new RenameResult
        {
            RenamedCount = renamedCount,
            TotalCount = entries.Count,
            SourceDeleted = sourceDeleted,
            SourceHasOtherFiles = hasOtherFiles,
            TargetDirectory = targetDirectory
        };
    }

    // Returns the output folder, or its period subfolder when one is requested.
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

    // Extracts the recognized PDFs, matched by full path so equally named ones in different folders do not clash.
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

    // Copies a single PDF to the target folder under its new name, if it was recognized.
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

    // Checks whether the receipt was recognized, as only recognized ones get a new name.
    private static bool IsRecognized(RenameEntry entry)
    {
        return !string.IsNullOrWhiteSpace(entry.NewName);
    }

    // Builds a safe target path for the new name that does not overwrite existing files.
    private static string GetTargetPath(string targetDirectory, RenameEntry entry)
    {
        return GetUniquePath(targetDirectory, ToSafeFileName(entry.NewName));
    }

    // Sends the source to the Recycle Bin and reports whether it is actually gone.
    private static bool TryDeleteSource(string inputPath)
    {
        // The user may cancel the shell's error dialog, so check that the file is actually gone.
        FileSystem.DeleteFile(inputPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.DoNothing);

        return !File.Exists(inputPath);
    }

    // Replaces characters not allowed in file names and makes sure the name ends with ".pdf".
    private static string ToSafeFileName(string name)
    {
        var safeName = string.Concat(name.Trim().Select(c => InvalidFileNameChars.Contains(c) ? InvalidCharReplacement : c));

        return safeName.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase) ? safeName : safeName + PdfExtension;
    }

    // Adds an index like " (2)" to the file name until it does not clash with an existing file.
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
