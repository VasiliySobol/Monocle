using System.IO;
using Monocle.Models;
using Monocle.Services;
using Monocle.Tests.TestUtilities;
using Monocle.ViewModels;

namespace Monocle.Tests.ViewModels;

// Message boxes are recorded by TestDialogHost; commands that open windows or shut the application down
// are not executed here. The rules file is a temporary one, never the user's.
public sealed class MonocleViewModelTests : IDisposable
{
    private const string ElectricityText = "За електроенергію. Період: 01 квітня 2026 - 30 квітня 2026";

    private readonly TempDirectory _temp = new();
    private readonly TestDialogHost _dialogs = new();
    private readonly MonocleViewModel _viewModel;

    public MonocleViewModelTests()
    {
        _viewModel = CreateViewModel();
    }

    public void Dispose() => _temp.Dispose();

    private string RulesPath => _temp.Combine("services.json");

    private MonocleViewModel CreateViewModel() => new(RulesPath, _dialogs);

    private List<string?> RecordPropertyChanges()
    {
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        return changes;
    }

    [Fact]
    public void NewViewModel_HasDefaults()
    {
        // Act
        var viewModel = CreateViewModel();

        // Assert
        Assert.Equal("YYYY.MM", viewModel.NamingPattern);
        Assert.Empty(viewModel.PreviewItems);
        Assert.Equal("0 файлів", viewModel.PreviewCountText);
        Assert.Equal("Почати перейменування", viewModel.RenameButtonText);
        Assert.False(viewModel.RenameCommand.CanExecute(null));
    }

    [Fact]
    public void InputPath_RecognizedPdf_BuildsPreview()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        // Act
        _viewModel.InputPath = path;

        // Assert
        var item = Assert.Single(_viewModel.PreviewItems);
        Assert.Equal("2026.04 Електроенергія.pdf", item.NewName);
        Assert.Equal("Перейменувати 1 файл", _viewModel.RenameButtonText);
    }

    [Fact]
    public void InputPath_NoPeriodInReceipt_UsesPreviousMonth()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "За електроенергію");
        var fallback = ReceiptPeriodService.GetFallbackPeriod(DateOnly.FromDateTime(DateTime.Now));

        // Act
        _viewModel.InputPath = path;

        // Assert
        var item = Assert.Single(_viewModel.PreviewItems);
        Assert.Equal($"{fallback:yyyy.MM} Електроенергія.pdf", item.NewName);
    }

    [Fact]
    public void InputPath_Archive_CountsOnlyRecognizedReceipts()
    {
        // Arrange
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("electricity.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("gas.pdf", TestFiles.CreatePdf("Плата за спожитий газ")),
            ("unknown.pdf", TestFiles.CreatePdf("Оплата за інтернет")));

        // Act
        _viewModel.InputPath = path;

        // Assert
        Assert.Equal(3, _viewModel.PreviewItems.Count);
        Assert.Equal(string.Empty, _viewModel.PreviewItems[2].NewName);
        Assert.Equal("Перейменувати 2 файли", _viewModel.RenameButtonText);
    }

    [Fact]
    public void PreviewCountText_Archive_CountsAllReceipts()
    {
        // Arrange
        var path = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("electricity.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("unknown.pdf", TestFiles.CreatePdf("Оплата за інтернет")));

        // Act
        _viewModel.InputPath = path;

        // Assert
        Assert.Equal("2 файли", _viewModel.PreviewCountText);
    }

    [Fact]
    public void InputPath_UnsupportedFile_ShowsStartRenaming()
    {
        // Arrange
        var path = _temp.Combine("notes.txt");
        File.WriteAllText(path, "text");

        // Act
        _viewModel.InputPath = path;

        // Assert
        Assert.Empty(_viewModel.PreviewItems);
        Assert.Equal("Почати перейменування", _viewModel.RenameButtonText);
    }

    [Fact]
    public void InputPath_Set_RaisesPropertyChanged()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        var changes = RecordPropertyChanges();

        // Act
        _viewModel.InputPath = path;

        // Assert
        Assert.Contains(nameof(MonocleViewModel.InputPath), changes);
        Assert.Contains(nameof(MonocleViewModel.PreviewItems), changes);
        Assert.Contains(nameof(MonocleViewModel.PreviewCountText), changes);
        Assert.Contains(nameof(MonocleViewModel.RenameButtonText), changes);
    }

    [Fact]
    public void NamingPattern_Set_IsSanitized()
    {
        // Act
        _viewModel.NamingPattern = "mm-yyyy abc";

        // Assert
        Assert.Equal("MM-YYYY ", _viewModel.NamingPattern);
    }

    [Fact]
    public void NamingPattern_Set_UpdatesPreview()
    {
        // Arrange
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        var changes = RecordPropertyChanges();

        // Act
        _viewModel.NamingPattern = "MM";

        // Assert
        var item = Assert.Single(_viewModel.PreviewItems);
        Assert.Equal("04 Електроенергія.pdf", item.NewName);
        Assert.Contains(nameof(MonocleViewModel.NamingPattern), changes);
        Assert.Contains(nameof(MonocleViewModel.PreviewItems), changes);
    }

    [Fact]
    public void OutputPath_Set_RaisesPropertyChanged()
    {
        // Arrange
        var changes = RecordPropertyChanges();

        // Act
        _viewModel.OutputPath = _temp.Path;

        // Assert
        Assert.Equal(_temp.Path, _viewModel.OutputPath);
        Assert.Equal([nameof(MonocleViewModel.OutputPath)], changes);
    }

    [Fact]
    public void DeleteSource_Set_RaisesPropertyChanged()
    {
        // Arrange
        var changes = RecordPropertyChanges();

        // Act
        _viewModel.DeleteSource = true;

        // Assert
        Assert.True(_viewModel.DeleteSource);
        Assert.Equal([nameof(MonocleViewModel.DeleteSource)], changes);
    }

    [Fact]
    public void CreateSubfolder_Set_RaisesPropertyChanged()
    {
        // Arrange
        var changes = RecordPropertyChanges();

        // Act
        _viewModel.CreateSubfolder = true;

        // Assert
        Assert.True(_viewModel.CreateSubfolder);
        Assert.Equal([nameof(MonocleViewModel.CreateSubfolder)], changes);
    }

    [Fact]
    public void RenameCommand_MissingOutputFolder_CannotExecute()
    {
        // Arrange
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        _viewModel.OutputPath = _temp.Combine("missing");

        // Act
        var canExecute = _viewModel.RenameCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void RenameCommand_SupportedInputAndExistingOutput_CanExecute()
    {
        // Arrange
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);
        _viewModel.OutputPath = _temp.Path;

        // Act
        var canExecute = _viewModel.RenameCommand.CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    [Fact]
    public void DropInputCommand_Path_SetsInputPath()
    {
        // Arrange
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        // Act
        _viewModel.DropInputCommand.Execute(path);

        // Assert
        Assert.Equal(path, _viewModel.InputPath);
        Assert.Single(_viewModel.PreviewItems);
    }

    [Fact]
    public void DropInputCommand_NotAPath_IsIgnored()
    {
        // Act
        _viewModel.DropInputCommand.Execute(42);

        // Assert
        Assert.Equal(string.Empty, _viewModel.InputPath);
    }

    [Fact]
    public void NewViewModel_IsUkrainian()
    {
        // Assert
        Assert.True(_viewModel.IsUkrainian);
        Assert.False(_viewModel.IsEnglish);
        Assert.Equal("_Файл", _viewModel.Text["MenuFile"]);
    }

    [Fact]
    public void SetLanguageCommand_English_TranslatesTexts()
    {
        // Arrange
        _viewModel.InputPath = TestFiles.WriteZip(_temp.Combine("receipts.zip"),
            ("electricity.pdf", TestFiles.CreatePdf(ElectricityText)),
            ("gas.pdf", TestFiles.CreatePdf("Плата за спожитий газ")));
        var changes = RecordPropertyChanges();

        // Act
        _viewModel.SetLanguageCommand.Execute(UiLanguage.English);

        // Assert
        Assert.True(_viewModel.IsEnglish);
        Assert.Equal("_File", _viewModel.Text["MenuFile"]);
        Assert.Equal("2 files", _viewModel.PreviewCountText);
        Assert.Equal("Rename 2 files", _viewModel.RenameButtonText);
        Assert.Contains(nameof(MonocleViewModel.Text), changes);
        Assert.Contains(nameof(MonocleViewModel.RenameButtonText), changes);
    }

    [Fact]
    public void SetLanguageCommand_English_KeepsUkrainianFileNames()
    {
        // Arrange
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        // Act
        _viewModel.SetLanguageCommand.Execute(UiLanguage.English);

        // Assert
        var item = Assert.Single(_viewModel.PreviewItems);
        Assert.Equal("2026.04 Електроенергія.pdf", item.NewName);
    }

    [Fact]
    public void SetLanguageCommand_NotALanguage_IsIgnored()
    {
        // Act
        _viewModel.SetLanguageCommand.Execute("English");

        // Assert
        Assert.True(_viewModel.IsUkrainian);
    }

    [Fact]
    public void InputPath_BrokenServiceRules_ShowsErrorAndDisablesRename()
    {
        // Arrange
        File.WriteAllText(RulesPath, "not json");
        _viewModel.OutputPath = _temp.Path;
        var path = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), ElectricityText);

        // Act
        _viewModel.InputPath = path;

        // Assert
        var (title, message, icon) = Assert.Single(_dialogs.Messages);
        Assert.Equal("Послуги", title);
        Assert.StartsWith($"Не вдалося прочитати список послуг:\n{RulesPath}: ", message);
        Assert.Equal(System.Windows.MessageBoxImage.Error, icon);
        Assert.Empty(_viewModel.PreviewItems);
        Assert.Equal("Почати перейменування", _viewModel.RenameButtonText);
        Assert.False(_viewModel.RenameCommand.CanExecute(null));
    }

    [Fact]
    public void RecognizeInput_ServiceRulesChanged_RecognizesAgain()
    {
        // Arrange
        _viewModel.InputPath = TestFiles.WritePdf(_temp.Combine("receipt.pdf"), "Оплата за інтернет");
        ServiceRuleFileService.Write(RulesPath, [new ServiceRule { Name = "Інтернет", Keys = ["за інтернет"] }]);

        // Act
        _viewModel.RecognizeInput();

        // Assert
        Assert.EndsWith(" Інтернет.pdf", Assert.Single(_viewModel.PreviewItems).NewName);
    }

    [Theory]
    [InlineData(UiLanguage.Ukrainian, "Версія ")]
    [InlineData(UiLanguage.English, "Version ")]
    public void AboutVersionText_ShowsAppVersion(UiLanguage language, string prefix)
    {
        // Act
        _viewModel.SetLanguageCommand.Execute(language);

        // Assert
        Assert.Matches($@"^{prefix}\d+\.\d+\.\d+$", _viewModel.AboutVersionText);
    }
}
