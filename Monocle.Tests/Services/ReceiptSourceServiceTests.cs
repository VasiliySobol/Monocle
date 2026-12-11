using System.IO;
using System.Text;
using Monocle.Services;
using Monocle.Tests.TestUtilities;

namespace Monocle.Tests.Services;

public sealed class ReceiptSourceServiceTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    [Theory]
    [InlineData("receipt.pdf", true)]
    [InlineData("RECEIPT.PDF", true)]
    [InlineData("receipt.zip", false)]
    [InlineData("receipt", false)]
    public void IsPdf_ChecksExtensionIgnoringCase(string path, bool expected)
    {
        Assert.Equal(expected, ReceiptSourceService.IsPdf(path));
    }

    [Theory]
    [InlineData("receipts.zip", true)]
    [InlineData("Receipts.ZIP", true)]
    [InlineData("receipts.pdf", false)]
    public void IsArchive_ChecksExtensionIgnoringCase(string path, bool expected)
    {
        Assert.Equal(expected, ReceiptSourceService.IsArchive(path));
    }

    [Fact]
    public void IsSupported_ExistingPdfOrZip_ReturnsTrue()
    {
        var pdf = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "Receipt");
        var zip = TestFiles.WriteZip(_temp.Combine("receipts.zip"));

        Assert.True(ReceiptSourceService.IsSupported(pdf));
        Assert.True(ReceiptSourceService.IsSupported(zip));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("missing.pdf")]
    public void IsSupported_MissingFile_ReturnsFalse(string fileName)
    {
        var path = string.IsNullOrWhiteSpace(fileName) ? fileName : _temp.Combine(fileName);

        Assert.False(ReceiptSourceService.IsSupported(path));
    }

    [Fact]
    public void IsSupported_OtherExtension_ReturnsFalse()
    {
        var path = _temp.Combine("notes.txt");
        File.WriteAllText(path, "text");

        Assert.False(ReceiptSourceService.IsSupported(path));
    }

    [Fact]
    public void Read_Pdf_ReturnsOneDocumentWithText()
    {
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "За електроенергію");

        var document = Assert.Single(ReceiptSourceService.Read(path));

        Assert.Equal(path, document.Name);
        Assert.Contains("За електроенергію", document.Text);
    }

    [Fact]
    public void Read_Archive_ReturnsOnlyPdfsWithFullNames()
    {
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("gas.pdf", TestFiles.CreatePdf("Газ")),
            ("2026/water.pdf", TestFiles.CreatePdf("Вода")),
            ("readme.txt", Encoding.UTF8.GetBytes("not a receipt")));

        var documents = ReceiptSourceService.Read(path);

        Assert.Equal(["gas.pdf", "2026/water.pdf"], documents.Select(document => document.Name));
        Assert.Contains("Вода", documents[1].Text);
    }

    [Fact]
    public void Read_ArchiveWithBrokenPdf_ReturnsItWithoutText()
    {
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("broken.pdf", Encoding.UTF8.GetBytes("not a pdf")),
            ("gas.pdf", TestFiles.CreatePdf("Газ")));

        var documents = ReceiptSourceService.Read(path);

        Assert.Equal(2, documents.Count);
        Assert.Null(documents[0].Text);
        Assert.NotNull(documents[1].Text);
    }

    [Fact]
    public void Read_BrokenArchive_ReturnsEmpty()
    {
        var path = _temp.Combine("broken.zip");
        File.WriteAllText(path, "not a zip");

        Assert.Empty(ReceiptSourceService.Read(path));
    }

    [Fact]
    public void Read_UnsupportedPath_ReturnsEmpty()
    {
        Assert.Empty(ReceiptSourceService.Read(_temp.Combine("missing.pdf")));
    }
}
