using System.IO;
using System.IO.Compression;
using RapidPdfReceiptOrganizer.Models;
using UglyToad.PdfPig;

namespace RapidPdfReceiptOrganizer.Services;

public static class RenameService
{
    private const string ZipExtension = ".zip";
    private const string PdfExtension = ".pdf";

    private static readonly Dictionary<string, string> ServiceNames = new()
    {
        { "КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ)", "Абонентське обслуговування Дніпроводоканал" },
        { "КП ТЕПЛОЕНЕРГО ДМР(ОБСЛУГОВУВАННЯ)", "Абонентське обслуговування Теплоенерго" },
        { "За вивіз сміття", "Вивіз сміття" },
        { "КП ЖИЛСЕРВІС-5 ДМР (СМІТТЯ)", "Вивіз сміття" },
        { "За воду та каналізацію", "Вода та каналізація" },
        { "Доставка газу", "Газ (доставка)" },
        { "Газорозпод.мер.", "Газ (доставка)" },
        { "Плата за спожитий газ", "Газ" },
        { "Нафтогаз України", "Газ" },
        { "За електроенергію", "Електроенергія" },
        { "Дніпровський міський енергоофіс", "Електроенергія" },
        { "Квартплата", "Квартплата" },
        { "ОСББ 33 квартал", "Квартплата" },
        { "За опалення та гарячу воду", "Опалення та гаряча вода" }
    };

    private static readonly List<string> ServiceKeys = new(ServiceNames.Keys);

    private static readonly string[] UkrainianMonthNames =
    {
        "Січень",
        "Лютий",
        "Березень",
        "Квітень",
        "Травень",
        "Червень",
        "Липень",
        "Серпень",
        "Вересень",
        "Жовтень",
        "Листопад",
        "Грудень"
    };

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
            var text = page.Text;

            var match = ServiceKeys.FirstOrDefault(key => text.Contains(key, StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                return ServiceNames[match] + PdfExtension;
            }
        }

        return null;
    }

    public static List<RenameEntry> GetRenameEntryListDirectly(string input)
    {
        var result = new List<RenameEntry>();

        try
        {
            using var document = PdfDocument.Open(input);
            result.Add(new RenameEntry { OldName = input, NewName = GetNewPotentialPdfName(document) ?? string.Empty });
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
                var newName = GetNewPotentialPdfName(document);

                result.Add(new RenameEntry { OldName = entry.FullName, NewName = newName ?? string.Empty });
            }

            return result;
        }
        catch
        {
            return result;
        }
    }

    public static RenameResult Rename(string inputPath, string outputPath, bool deleteSource, bool createSubfolder,
        IEnumerable<RenameEntry> entries)
    {
        var targetDirectory = createSubfolder ? Path.Combine(outputPath, GetSubfolderName()) : outputPath;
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

    private static string GetSubfolderName()
    {
        var now = DateTime.Now;
        var prevMonth = now.AddMonths(-1);
        var year = prevMonth.Month == 12 ? prevMonth.Year : now.Year;

        return $"{year}.{prevMonth.Month:D2} {UkrainianMonthNames[prevMonth.Month - 1]}";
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