using System.IO;
using System.IO.Compression;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Writer;

namespace Monocle.Tests.TestUtilities;

public static class TestFiles
{
    // Standard 14 fonts have no Cyrillic glyphs, so a system TrueType font is embedded instead.
    private static readonly string FontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");

    public static byte[] CreatePdf(string text)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddTrueTypeFont(File.ReadAllBytes(FontPath));
        var page = builder.AddPage(PageSize.A4);
        page.AddText(text, 12, new PdfPoint(25, 700), font);

        return builder.Build();
    }

    public static string WritePdf(string path, string text)
    {
        File.WriteAllBytes(path, CreatePdf(text));

        return path;
    }

    public static string WriteZip(string path, params (string EntryName, byte[] Content)[] entries)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);

        foreach (var (entryName, content) in entries)
        {
            using var stream = archive.CreateEntry(entryName).Open();
            stream.Write(content);
        }

        return path;
    }
}
