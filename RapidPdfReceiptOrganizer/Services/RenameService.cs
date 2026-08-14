using System.IO;
using System.IO.Compression;
using RapidPdfReceiptOrganizer.Models;
using UglyToad.PdfPig;

namespace RapidPdfReceiptOrganizer.Services;

public class RenameService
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
                using var archive = ZipFile.OpenRead(input);
                return new FileObjectModel
                {
                    FilePath = input,
                    PdfEntries = archive.Entries
                        .Where(e => e.FullName.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase))
                        .Select(e => e.FullName)
                        .ToList()
                };
            }
            case PdfExtension:
            {
                return new FileObjectModel
                {
                    FilePath = input,
                    PdfEntries = new List<string> { input }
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

    public static string? ParsePdfDirectly(string input)
    {
        try
        {
            using var document = PdfDocument.Open(input);

            foreach (var page in document.GetPages())
            {
                var text = page.Text;

                var match = ServiceKeys.FirstOrDefault(key => text.Contains(key, StringComparison.OrdinalIgnoreCase));

                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public static string? ParsePdfArchived(string archivePath)
    {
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

                foreach (var page in document.GetPages())
                {
                    var text = page.Text;

                    var match = ServiceKeys.FirstOrDefault(key => text.Contains(key, StringComparison.OrdinalIgnoreCase));

                    if (match != null)
                    {
                        return match;
                    }
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public static string GetPreview(string input)
    {
        var key = ParsePdfDirectly(input);

        if (key != null && ServiceNames.TryGetValue(key, out var value))
        {
            return value;
        }

        return input;
    }

    public void Rename(string inputPath, string outputPath, bool deleteSource, bool createSubfolder)
    {
    }
}