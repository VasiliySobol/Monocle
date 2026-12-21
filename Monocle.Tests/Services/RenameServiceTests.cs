using System.IO;
using System.Text;
using Monocle.Models;
using Monocle.Services;
using Monocle.Tests.TestUtilities;

namespace Monocle.Tests.Services;

// Deleting the source is checked only where it must be skipped: a real deletion goes to the Recycle Bin.
public sealed class RenameServiceTests : IDisposable
{
    private const string ElectricityText = "За електроенергію. Період: 01 квітня 2026 - 30 квітня 2026";
    // Has no period, so it takes the other receipts' one.
    private const string WaterText = "За воду та каналізацію";

    private static readonly DateOnly FallbackPeriod = new(2025, 12, 1);

    private static IReadOnlyList<ServiceRule> ReadDefaultRules() => ServiceRecognitionService.DefaultRules;

    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    private string OutputPath => _temp.Combine("output");

    private RenameOptions CreateOptions(bool deleteSource = false, bool createSubfolder = false)
    {
        return new RenameOptions
        {
            OutputPath = OutputPath,
            DeleteSource = deleteSource,
            CreateSubfolder = createSubfolder,
            NamingPattern = "YYYY.MM",
            FallbackPeriod = FallbackPeriod
        };
    }

    [Fact]
    public void GetRenameEntries_RecognizedPdf_ReturnsServiceNameAndPeriod()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        // Act
        var entries = RenameService.GetRenameEntries(path, ReadDefaultRules);

        // Assert
        var entry = Assert.Single(entries);
        Assert.Equal(path, entry.OldName);
        Assert.Equal("Електроенергія.pdf", entry.NewName);
        Assert.Equal(new DateOnly(2026, 4, 1), entry.Period);
    }

    [Fact]
    public void GetRenameEntries_UnrecognizedPdf_ReturnsEmptyNewName()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "Оплата за інтернет");

        // Act
        var entries = RenameService.GetRenameEntries(path, ReadDefaultRules);

        // Assert
        var entry = Assert.Single(entries);
        Assert.Equal(string.Empty, entry.NewName);
    }

    [Fact]
    public void GetRenameEntries_Archive_FillsMissingPeriodWithCommonOne()
    {
        // Arrange
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("electricity.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("water.pdf", TestFiles.CreatePdf(WaterText)),
            ("broken.pdf", Encoding.UTF8.GetBytes("not a pdf")));

        // Act
        var entries = RenameService.GetRenameEntries(path, ReadDefaultRules);

        // Assert
        Assert.Equal("Вода та каналізація.pdf", entries[1].NewName);
        Assert.Equal(new DateOnly(2026, 4, 1), entries[1].Period);
        Assert.Equal(string.Empty, entries[2].NewName);
    }

    [Fact]
    public void GetRenameEntries_UnsupportedPath_ReturnsEmpty()
    {
        // Arrange
        var path = _temp.Combine("missing.pdf");

        // Act
        var entries = RenameService.GetRenameEntries(path, ReadDefaultRules);

        // Assert
        Assert.Empty(entries);
    }

    [Fact]
    public void GetRenameEntries_GivenRules_RecognizesWithThem()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "Оплата за інтернет");
        ServiceRule[] rules = [new() { Name = "Інтернет", Keys = ["за інтернет"] }];

        // Act
        var entries = RenameService.GetRenameEntries(path, () => rules);

        // Assert
        Assert.Equal("Інтернет.pdf", Assert.Single(entries).NewName);
    }

    [Fact]
    public void GetRenameEntries_NoReceipts_DoesNotReadRules()
    {
        // Arrange
        var rulesRead = false;

        // Act
        var entries = RenameService.GetRenameEntries(_temp.Combine("missing.pdf"), () =>
        {
            rulesRead = true;
            throw new InvalidDataException("broken rules");
        });

        // Assert
        Assert.Empty(entries);
        Assert.False(rulesRead);
    }

    [Fact]
    public void Rename_SinglePdf_CopiesUnderNewNameAndKeepsSource()
    {
        // Arrange
        var input = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        RenameEntry[] entries = [new() { OldName = input, NewName = "2026.04 Електроенергія.pdf" }];
        var options = CreateOptions();

        // Act
        var result = RenameService.Rename(input, options, entries);

        // Assert
        Assert.Equal(1, result.RenamedCount);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(OutputPath, result.TargetDirectory);
        Assert.True(File.Exists(Path.Combine(OutputPath, "2026.04 Електроенергія.pdf")));
        Assert.True(File.Exists(input));
    }

    [Fact]
    public void Rename_CreateSubfolder_WritesIntoPeriodSubfolder()
    {
        // Arrange
        var input = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        RenameEntry[] entries = [new() { OldName = input, NewName = "Електроенергія.pdf", Period = new DateOnly(2026, 4, 1) }];
        var options = CreateOptions(createSubfolder: true);

        // Act
        var result = RenameService.Rename(input, options, entries);

        // Assert
        Assert.Equal(Path.Combine(OutputPath, "2026.04 Квітень"), result.TargetDirectory);
        Assert.True(File.Exists(Path.Combine(result.TargetDirectory, "Електроенергія.pdf")));
    }

    [Fact]
    public void Rename_UnsafeName_ReplacesInvalidCharsAndAddsExtension()
    {
        // Arrange
        var input = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        RenameEntry[] entries = [new() { OldName = input, NewName = " Газ:доставка " }];
        var options = CreateOptions();

        // Act
        RenameService.Rename(input, options, entries);

        // Assert
        Assert.True(File.Exists(Path.Combine(OutputPath, "Газ_доставка.pdf")));
    }

    [Fact]
    public void Rename_ExistingTargetFile_AddsIndexInsteadOfOverwriting()
    {
        // Arrange
        var input = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        Directory.CreateDirectory(OutputPath);
        File.WriteAllText(Path.Combine(OutputPath, "Газ.pdf"), "existing");
        RenameEntry[] entries = [new() { OldName = input, NewName = "Газ.pdf" }];
        var options = CreateOptions();

        // Act
        RenameService.Rename(input, options, entries);

        // Assert
        Assert.Equal("existing", File.ReadAllText(Path.Combine(OutputPath, "Газ.pdf")));
        Assert.True(File.Exists(Path.Combine(OutputPath, "Газ (2).pdf")));
    }

    [Fact]
    public void Rename_ArchiveWithUnrecognizedPdf_SkipsItAndKeepsSource()
    {
        // Arrange
        var input = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("a/electricity.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("b/unknown.pdf", TestFiles.CreatePdf("Оплата за інтернет")));
        RenameEntry[] entries =
        [
            new() { OldName = "a/electricity.pdf", NewName = "Електроенергія.pdf" },
            new() { OldName = "b/unknown.pdf", NewName = string.Empty }
        ];
        var options = CreateOptions(deleteSource: true);

        // Act
        var result = RenameService.Rename(input, options, entries);

        // Assert
        Assert.Equal(1, result.RenamedCount);
        Assert.Equal(2, result.TotalCount);
        Assert.False(result.SourceDeleted);
        Assert.True(File.Exists(input));
        Assert.Single(Directory.GetFiles(OutputPath));
    }

    [Fact]
    public void Rename_ArchiveWithOtherFiles_KeepsSource()
    {
        // Arrange
        var input = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("electricity.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("readme.txt", Encoding.UTF8.GetBytes("not a receipt")));
        RenameEntry[] entries = [new() { OldName = "electricity.pdf", NewName = "Електроенергія.pdf" }];
        var options = CreateOptions(deleteSource: true);

        // Act
        var result = RenameService.Rename(input, options, entries);

        // Assert
        Assert.Equal(1, result.RenamedCount);
        Assert.True(result.SourceHasOtherFiles);
        Assert.False(result.SourceDeleted);
        Assert.True(File.Exists(input));
    }

    [Fact]
    public void Rename_ArchiveSameNamesInDifferentFolders_KeepsBoth()
    {
        // Arrange
        var input = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("a/receipt.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("b/receipt.pdf", TestFiles.CreatePdf(ElectricityText)));
        RenameEntry[] entries =
        [
            new() { OldName = "a/receipt.pdf", NewName = "Електроенергія.pdf" },
            new() { OldName = "b/receipt.pdf", NewName = "Електроенергія.pdf" }
        ];
        var options = CreateOptions();

        // Act
        var result = RenameService.Rename(input, options, entries);

        // Assert
        Assert.Equal(2, result.RenamedCount);
        Assert.True(File.Exists(Path.Combine(OutputPath, "Електроенергія.pdf")));
        Assert.True(File.Exists(Path.Combine(OutputPath, "Електроенергія (2).pdf")));
    }
}
