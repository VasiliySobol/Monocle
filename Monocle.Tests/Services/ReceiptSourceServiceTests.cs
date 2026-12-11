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
        // Act
        var isPdf = ReceiptSourceService.IsPdf(path);

        // Assert
        Assert.Equal(expected, isPdf);
    }

    [Theory]
    [InlineData("receipts.zip", true)]
    [InlineData("Receipts.ZIP", true)]
    [InlineData("receipts.pdf", false)]
    public void IsArchive_ChecksExtensionIgnoringCase(string path, bool expected)
    {
        // Act
        var isArchive = ReceiptSourceService.IsArchive(path);

        // Assert
        Assert.Equal(expected, isArchive);
    }

    [Fact]
    public void IsSupported_ExistingPdf_ReturnsTrue()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "Receipt");

        // Act
        var isSupported = ReceiptSourceService.IsSupported(path);

        // Assert
        Assert.True(isSupported);
    }

    [Fact]
    public void IsSupported_ExistingZip_ReturnsTrue()
    {
        // Arrange
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"));

        // Act
        var isSupported = ReceiptSourceService.IsSupported(path);

        // Assert
        Assert.True(isSupported);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("missing.pdf")]
    public void IsSupported_MissingFile_ReturnsFalse(string fileName)
    {
        // Arrange
        var path = string.IsNullOrWhiteSpace(fileName) ? fileName : _temp.Combine(fileName);

        // Act
        var isSupported = ReceiptSourceService.IsSupported(path);

        // Assert
        Assert.False(isSupported);
    }

    [Fact]
    public void IsSupported_OtherExtension_ReturnsFalse()
    {
        // Arrange
        var path = _temp.Combine("notes.txt");
        File.WriteAllText(path, "text");

        // Act
        var isSupported = ReceiptSourceService.IsSupported(path);

        // Assert
        Assert.False(isSupported);
    }

    [Fact]
    public void Read_Pdf_ReturnsOneDocumentWithText()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "За електроенергію");

        // Act
        var documents = ReceiptSourceService.Read(path);

        // Assert
        var document = Assert.Single(documents);
        Assert.Equal(path, document.Name);
        Assert.Contains("За електроенергію", document.Text);
    }

    [Fact]
    public void Read_Archive_ReturnsOnlyPdfsWithFullNames()
    {
        // Arrange
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("gas.pdf", TestFiles.CreatePdf("Газ")),
            ("2026/water.pdf", TestFiles.CreatePdf("Вода")),
            ("readme.txt", Encoding.UTF8.GetBytes("not a receipt")));

        // Act
        var documents = ReceiptSourceService.Read(path);

        // Assert
        Assert.Equal(["gas.pdf", "2026/water.pdf"], documents.Select(document => document.Name));
        Assert.Contains("Вода", documents[1].Text);
    }

    [Fact]
    public void Read_ArchiveWithBrokenPdf_ReturnsItWithoutText()
    {
        // Arrange
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("broken.pdf", Encoding.UTF8.GetBytes("not a pdf")),
            ("gas.pdf", TestFiles.CreatePdf("Газ")));

        // Act
        var documents = ReceiptSourceService.Read(path);

        // Assert
        Assert.Equal(2, documents.Count);
        Assert.Null(documents[0].Text);
        Assert.NotNull(documents[1].Text);
    }

    [Fact]
    public void Read_BrokenArchive_ReturnsEmpty()
    {
        // Arrange
        var path = _temp.Combine("broken.zip");
        File.WriteAllText(path, "not a zip");

        // Act
        var documents = ReceiptSourceService.Read(path);

        // Assert
        Assert.Empty(documents);
    }

    [Fact]
    public void Read_UnsupportedPath_ReturnsEmpty()
    {
        // Arrange
        var path = _temp.Combine("missing.pdf");

        // Act
        var documents = ReceiptSourceService.Read(path);

        // Assert
        Assert.Empty(documents);
    }
}
