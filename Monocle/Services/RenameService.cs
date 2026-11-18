using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using Monocle.Models;
using UglyToad.PdfPig;

namespace Monocle.Services;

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

    private const string YearToken = "YYYY";
    private const string MonthToken = "MM";

    // Only the date part is allowed in the naming pattern: tokens, digits and simple separators.
    private static readonly Regex InvalidPatternCharsRegex = new(@"[^YM0-9.\-_ ]");

    // A standalone 4-digit year / 2-digit month written explicitly in the naming pattern.
    private static readonly Regex LiteralYearRegex = new(@"(?<!\d)\d{4}(?!\d)");
    private static readonly Regex LiteralMonthRegex = new(@"(?<!\d)(0[1-9]|1[0-2])(?!\d)");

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

    // Receipts write the period with the month name in the genitive case: "червня 2026".
    private static readonly string[] UkrainianMonthGenitiveNames =
    {
        "січня",
        "лютого",
        "березня",
        "квітня",
        "травня",
        "червня",
        "липня",
        "серпня",
        "вересня",
        "жовтня",
        "листопада",
        "грудня"
    };

    private static readonly string MonthGenitiveAlternatives = string.Join("|", UkrainianMonthGenitiveNames);

    private const RegexOptions PeriodRegexOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // Electricity: "01 квітня 2026 - 30 квітня 2026", the period is the month of the start date.
    private static readonly Regex DateRangePeriodRegex = new(
        $@"\d{{1,2}}\s*(?<month>{MonthGenitiveAlternatives})\s*(?<year>\d{{4}})\s*[-–—]\s*\d{{1,2}}\s*(?:{MonthGenitiveAlternatives})\s*\d{{4}}",
        PeriodRegexOptions);

    // Rent: "період 03.2026" (or "период 03.2026").
    private static readonly Regex NumericPeriodRegex = new(
        @"пер[іи]од\D{0,20}?(?<month>0[1-9]|1[0-2])\.(?<year>\d{4})",
        PeriodRegexOptions);

    // Other utilities: "червня 2026". A day number in front means a date, not a period.
    private static readonly Regex MonthNamePeriodRegex = new(
        $@"(?<!\d\s*)(?<month>{MonthGenitiveAlternatives})\s*(?<year>\d{{4}})",
        PeriodRegexOptions);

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

    private static DateOnly? GetReceiptPeriod(PdfDocument document)
    {
        var text = string.Join("\n", document.GetPages().Select(page => page.Text));

        // The most specific formats go first, so a date range is not taken for a bare "month year".
        var match = DateRangePeriodRegex.Match(text);

        if (!match.Success)
        {
            match = NumericPeriodRegex.Match(text);
        }

        if (!match.Success)
        {
            match = MonthNamePeriodRegex.Match(text);
        }

        if (!match.Success)
        {
            return null;
        }

        var monthValue = match.Groups["month"].Value;
        var month = int.TryParse(monthValue, out var numericMonth)
            ? numericMonth
            : Array.FindIndex(UkrainianMonthGenitiveNames,
                name => name.Equals(monthValue, StringComparison.OrdinalIgnoreCase)) + 1;

        return new DateOnly(int.Parse(match.Groups["year"].Value), month, 1);
    }

    private static RenameEntry CreateRenameEntry(string oldName, PdfDocument document)
    {
        return new RenameEntry
        {
            OldName = oldName,
            NewName = GetNewPotentialPdfName(document) ?? string.Empty,
            Period = GetReceiptPeriod(document)
        };
    }

    // The period of the receipts that have one, if it is the same for all of them.
    public static DateOnly? GetCommonPeriod(IEnumerable<RenameEntry> entries)
    {
        var periods = entries
            .Where(entry => entry.Period.HasValue)
            .Select(entry => entry.Period!.Value)
            .Distinct()
            .ToList();

        return periods.Count == 1 ? periods[0] : null;
    }

    // Some receipts (e.g. Dniprovodokanal service) do not mention the period, they take the common one.
    private static void FillMissingPeriods(List<RenameEntry> entries)
    {
        var commonPeriod = GetCommonPeriod(entries);

        if (commonPeriod == null)
        {
            return;
        }

        foreach (var entry in entries.Where(entry => entry.Period == null))
        {
            entry.Period = commonPeriod;
        }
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

            FillMissingPeriods(result);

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
            ? Path.Combine(outputPath, GetSubfolderName(namingPattern, GetCommonPeriod(entries)))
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

    // YYYY / MM tokens resolve to the receipt period, or to the previous month (and its year) when the receipt
    // has none. A literal year or month in the pattern wins.
    public static (int Year, int Month) ResolvePeriod(string pattern, DateOnly? period)
    {
        var prevMonth = DateTime.Now.AddMonths(-1);
        var year = period?.Year ?? prevMonth.Year;
        var month = period?.Month ?? prevMonth.Month;

        if (!pattern.Contains(YearToken))
        {
            var literalYear = LiteralYearRegex.Match(pattern);

            if (literalYear.Success)
            {
                year = int.Parse(literalYear.Value);
            }
        }

        if (!pattern.Contains(MonthToken))
        {
            var literalMonth = LiteralMonthRegex.Match(pattern);

            if (literalMonth.Success)
            {
                month = int.Parse(literalMonth.Value);
            }
        }

        return (year, month);
    }

    public static string ApplyNamingPattern(string pattern, string baseName, DateOnly? period)
    {
        var (year, month) = ResolvePeriod(pattern, period);

        var datePart = pattern
            .Replace(YearToken, year.ToString())
            .Replace(MonthToken, month.ToString("D2"))
            .Trim();

        return string.IsNullOrEmpty(datePart) ? baseName : $"{datePart} {baseName}";
    }

    // The pattern describes the date part only, so everything else is dropped.
    public static string SanitizeNamingPattern(string pattern)
    {
        return InvalidPatternCharsRegex.Replace(pattern.ToUpperInvariant(), string.Empty);
    }

    private static string GetSubfolderName(string pattern, DateOnly? period)
    {
        var (year, month) = ResolvePeriod(pattern, period);

        return $"{year}.{month:D2} {UkrainianMonthNames[month - 1]}";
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