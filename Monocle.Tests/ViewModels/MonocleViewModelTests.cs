using System.IO;
using Monocle.Services;
using Monocle.Tests.TestUtilities;
using Monocle.ViewModels;

namespace Monocle.Tests.ViewModels;

// Commands that open dialogs, show a MessageBox or shut the application down are not executed here.
public sealed class MonocleViewModelTests : IDisposable
{
    private const string ElectricityText = "За електроенергію. Період: 01 квітня 2026 - 30 квітня 2026";

    private readonly TempDirectory _temp = new();
    private readonly MonocleViewModel _viewModel = new();

    public void Dispose() => _temp.Dispose();

    private List<string?> RecordPropertyChanges()
    {
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        return changes;
    }

    [Fact]
    public void NewViewModel_HasDefaults()
    {
        Assert.Equal("YYYY.MM", _viewModel.NamingPattern);
        Assert.Empty(_viewModel.PreviewItems);
        Assert.Equal("Start renaming", _viewModel.RenameButtonText);
        Assert.False(_viewModel.RenameCommand.CanExecute(null));
    }

    [Fact]
    public void InputPath_RecognizedPdf_BuildsPreview()
    {
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        var item = Assert.Single(_viewModel.PreviewItems);
        Assert.Equal("2026.04 Електроенергія.pdf", item.NewName);
        Assert.Equal("Rename 1 file", _viewModel.RenameButtonText);
    }

    [Fact]
    public void InputPath_NoPeriodInReceipt_UsesPreviousMonth()
    {
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "За електроенергію");

        var fallback = ReceiptPeriodService.GetFallbackPeriod(DateOnly.FromDateTime(DateTime.Now));
        Assert.Equal($"{fallback:yyyy.MM} Електроенергія.pdf", Assert.Single(_viewModel.PreviewItems).NewName);
    }

    [Fact]
    public void InputPath_Archive_CountsOnlyRecognizedReceipts()
    {
        _viewModel.InputPath = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("electricity.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("gas.pdf", TestFiles.CreatePdf("Плата за спожитий газ")),
            ("unknown.pdf", TestFiles.CreatePdf("Оплата за інтернет")));

        Assert.Equal(3, _viewModel.PreviewItems.Count);
        Assert.Equal(string.Empty, _viewModel.PreviewItems[2].NewName);
        Assert.Equal("Rename 2 files", _viewModel.RenameButtonText);
    }

    [Fact]
    public void InputPath_Set_RaisesPropertyChanged()
    {
        var changes = RecordPropertyChanges();

        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        Assert.Contains(nameof(MonocleViewModel.InputPath), changes);
        Assert.Contains(nameof(MonocleViewModel.PreviewItems), changes);
        Assert.Contains(nameof(MonocleViewModel.RenameButtonText), changes);
    }

    [Fact]
    public void NamingPattern_Set_IsSanitized()
    {
        _viewModel.NamingPattern = "mm-yyyy abc";

        Assert.Equal("MM-YYYY ", _viewModel.NamingPattern);
    }

    [Fact]
    public void NamingPattern_Set_UpdatesPreview()
    {
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        var changes = RecordPropertyChanges();

        _viewModel.NamingPattern = "MM";

        Assert.Equal("04 Електроенергія.pdf", Assert.Single(_viewModel.PreviewItems).NewName);
        Assert.Contains(nameof(MonocleViewModel.NamingPattern), changes);
        Assert.Contains(nameof(MonocleViewModel.PreviewItems), changes);
    }

    [Fact]
    public void SimpleProperties_Set_RaisePropertyChanged()
    {
        var changes = RecordPropertyChanges();

        _viewModel.OutputPath = _temp.Path;
        _viewModel.DeleteSource = true;
        _viewModel.CreateSubfolder = true;

        Assert.Equal(
            [nameof(MonocleViewModel.OutputPath), nameof(MonocleViewModel.DeleteSource), nameof(MonocleViewModel.CreateSubfolder)],
            changes);
        Assert.Equal(_temp.Path, _viewModel.OutputPath);
        Assert.True(_viewModel.DeleteSource);
        Assert.True(_viewModel.CreateSubfolder);
    }

    [Fact]
    public void RenameCommand_CanExecute_RequiresSupportedInputAndExistingOutput()
    {
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        _viewModel.OutputPath = _temp.Combine("missing");
        Assert.False(_viewModel.RenameCommand.CanExecute(null));

        _viewModel.OutputPath = _temp.Path;
        Assert.True(_viewModel.RenameCommand.CanExecute(null));
    }

    [Fact]
    public void DropInputCommand_Path_SetsInputPath()
    {
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        _viewModel.DropInputCommand.Execute(path);

        Assert.Equal(path, _viewModel.InputPath);
        Assert.Single(_viewModel.PreviewItems);
    }

    [Fact]
    public void DropInputCommand_NotAPath_IsIgnored()
    {
        _viewModel.DropInputCommand.Execute(42);

        Assert.Equal(string.Empty, _viewModel.InputPath);
    }

    [Fact]
    public void InputPath_UnsupportedFile_ShowsStartRenaming()
    {
        var path = _temp.Combine("notes.txt");
        File.WriteAllText(path, "text");

        _viewModel.InputPath = path;

        Assert.Empty(_viewModel.PreviewItems);
        Assert.Equal("Start renaming", _viewModel.RenameButtonText);
    }
}
