using System.IO;
using System.IO.Compression;
using Monocle.Models;
using UglyToad.PdfPig;

namespace Monocle.Services;

public static class RenameService
{
    private const string ZipExtension = ".zip";
    private const string PdfExtension = ".pdf";

    public static FileObjectModel GetPdfEntries(string input)
    {
        if (!IsValidPath(input))
        {
            return new FileObjectModel();
        }

        switch (Path.GetExtension(input).ToLowerInvariant())
        {
            case ZipExtension:
            {
                return new FileObjectModel
                {
                    FilePath = input,
                    PdfEntries = GetRenameEntryListArchived(input)
                };
            }
            case PdfExtension:
            {
                return new FileObjectModel
                {
                    FilePath = input,
                    PdfEntries = GetRenameEntryListDirectly(input)
                };
            }
            default:
            {
                return new FileObjectModel();
            }
        }
    }

    public static bool IsValidPath(string inputPath)
    {
        if (string.IsNullOrWhiteSpace(inputPath) || !File.Exists(inputPath))
        {
            return false;
        }

        var fileExtension = Path.GetExtension(inputPath);

        return fileExtension.Equals(ZipExtension, StringComparison.OrdinalIgnoreCase) ||
               fileExtension.Equals(PdfExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static void Extract(string input, string output)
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

    private static string? GetNewPotentialPdfName(PdfDocument document)
    {
        foreach (var page in document.GetPages())
        {
            var serviceName = ServiceRecognitionService.Recognize(page.Text);

            if (serviceName != null)
            {
                return serviceName + PdfExtension;
            }
        }

        return null;
    }

    private static RenameEntry CreateRenameEntry(string oldName, PdfDocument document)
    {
        return new RenameEntry
        {
            OldName = oldName,
            NewName = GetNewPotentialPdfName(document) ?? string.Empty,
            Period = ReceiptPeriodService.Parse(string.Join("\n", document.GetPages().Select(page => page.Text)))
        };
    }

    public static List<RenameEntry> GetRenameEntryListDirectly(string input)
    {
        var result = new List<RenameEntry>();

        try
        {
            using var document = PdfDocument.Open(input);
            result.Add(CreateRenameEntry(input, document));
        }
        catch
        {
            result.Add(new RenameEntry { OldName = input, NewName = string.Empty });
        }

        return result;
    }

    public static List<RenameEntry> GetRenameEntryListArchived(string archivePath)
    {
        var result = new List<RenameEntry>();

        try
        {
            using var archive = ZipFile.OpenRead(archivePath);

            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                using var entryStream = entry.Open();
                using var buffer = new MemoryStream();
                entryStream.CopyTo(buffer);
                buffer.Position = 0;

                using var document = PdfDocument.Open(buffer);
                result.Add(CreateRenameEntry(entry.FullName, document));
            }

            ReceiptPeriodService.FillMissingPeriods(result);

            return result;
        }
        catch
        {
            return result;
        }
    }

    public static RenameResult Rename(string inputPath, string outputPath, bool deleteSource, bool createSubfolder,
        string namingPattern, IReadOnlyCollection<RenameEntry> entries)
    {
        var targetDirectory = createSubfolder
            ? Path.Combine(outputPath, NamingPatternService.GetSubfolderName(namingPattern, ReceiptPeriodService.GetCommonPeriod(entries)))
            : outputPath;
        Directory.CreateDirectory(targetDirectory);

        var newNames = BuildNewNameMap(entries);
        var isArchive = Path.GetExtension(inputPath).Equals(ZipExtension, StringComparison.OrdinalIgnoreCase);
        var tempDirectory = isArchive ? Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")) : null;

        try
        {
            var sourceFiles = GetSourceFiles(inputPath, tempDirectory);
            var renamedCount = RenameFiles(sourceFiles, newNames, targetDirectory, move: isArchive);
            var sourceDeleted = TryDeleteSource(inputPath, deleteSource, renamedCount, sourceFiles.Length);

            return new RenameResult
            {
                RenamedCount = renamedCount,
                TotalCount = sourceFiles.Length,
                SourceDeleted = sourceDeleted,
                TargetDirectory = targetDirectory
            };
        }
        finally
        {
            DeleteTempDirectory(tempDirectory);
        }
    }

    private static Dictionary<string, string> BuildNewNameMap(IEnumerable<RenameEntry> entries)
    {
        var newNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in entries)
        {
            if (!string.IsNullOrWhiteSpace(entry.NewName))
            {
                newNames[Path.GetFileName(entry.OldName)] = entry.NewName;
            }
        }

        return newNames;
    }

    // For an archive the PDFs are extracted to tempDirectory, a single PDF is used in place.
    private static string[] GetSourceFiles(string inputPath, string? tempDirectory)
    {
        if (tempDirectory == null)
        {
            return new[] { inputPath };
        }

        Directory.CreateDirectory(tempDirectory);
        Extract(inputPath, tempDirectory);

        return Directory.GetFiles(tempDirectory);
    }

    private static int RenameFiles(string[] sourceFiles, Dictionary<string, string> newNames, string targetDirectory,
        bool move)
    {
        var renamedCount = 0;

        foreach (var sourceFile in sourceFiles)
        {
            if (!newNames.TryGetValue(Path.GetFileName(sourceFile), out var newName))
            {
                continue;
            }

            var destination = GetUniquePath(targetDirectory, ToSafeFileName(newName));

            if (move)
            {
                File.Move(sourceFile, destination);
            }
            else
            {
                File.Copy(sourceFile, destination);
            }

            renamedCount++;
        }

        return renamedCount;
    }

    // Keep the source if some PDFs were not renamed, otherwise they would be lost.
    private static bool TryDeleteSource(string inputPath, bool deleteSource, int renamedCount, int totalCount)
    {
        if (!deleteSource || renamedCount != totalCount)
        {
            return false;
        }

        File.Delete(inputPath);

        return true;
    }

    private static void DeleteTempDirectory(string? tempDirectory)
    {
        if (tempDirectory != null && Directory.Exists(tempDirectory))
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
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