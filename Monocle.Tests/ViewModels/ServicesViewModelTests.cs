using System.IO;
using System.Windows;
using Monocle.Models;
using Monocle.Services;
using Monocle.Tests.TestUtilities;
using Monocle.ViewModels;

namespace Monocle.Tests.ViewModels;

// The rules file is a temporary one and the dialogs are recorded, so every command runs here.
// Closing is checked through CloseRequested and ConfirmDiscard, which the window's Closing event calls.
public sealed class ServicesViewModelTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly TestDialogHost _dialogs = new();
    private readonly List<bool> _closeRequests = [];
    private readonly ServicesViewModel _viewModel;

    public ServicesViewModelTests()
    {
        ServiceRuleFileService.Write(RulesPath,
        [
            new() { Name = "Газ", Keys = ["Плата за спожитий газ", "Нафтогаз України"] },
            new() { Name = "Квартплата", Keys = ["ОСББ 33 квартал"] },
            new() { Name = "Вода", Keys = ["За воду"] }
        ]);
        _viewModel = CreateViewModel();
    }

    public void Dispose() => _temp.Dispose();

    private string RulesPath => _temp.Combine("services.json");

    private List<string> Names => _viewModel.Rules.Select(rule => rule.Name).ToList();

    private ServicesViewModel CreateViewModel(UiLanguage language = UiLanguage.Ukrainian)
    {
        var viewModel = new ServicesViewModel(_dialogs, RulesPath, language);
        viewModel.CloseRequested += saved => _closeRequests.Add(saved);

        return viewModel;
    }

    // Without a file the default rules apply.
    private void LoadDefaultList()
    {
        File.Delete(RulesPath);
        _viewModel.Load();
    }

    private List<(string Name, string Keys)> ReadSavedRules()
    {
        return ServiceRuleFileService.Read(RulesPath).Select(rule => (rule.Name, string.Join("|", rule.Keys))).ToList();
    }

    [Fact]
    public void Text_FollowsGivenLanguage()
    {
        // Act
        var title = CreateViewModel(UiLanguage.English).Text["ServicesTitle"];

        // Assert
        Assert.Equal("Services", title);
    }

    [Fact]
    public void Load_ShowsRulesWithKeysOnOneLineAndBlankRowForNewService()
    {
        // Act
        _viewModel.Load();

        // Assert
        Assert.Equal("Плата за спожитий газ; Нафтогаз України", _viewModel.Rules[0].Keys);
        Assert.Equal(["Газ", "Квартплата", "Вода", ""], Names);
        Assert.Equal(string.Empty, _viewModel.Rules[3].Keys);
        // The blank row is not saved, so it is no change
        Assert.False(_viewModel.HasChanges);
    }

    [Fact]
    public void NewViewModel_CannotSaveOrAddBeforeLoad()
    {
        // Assert
        Assert.False(_viewModel.SaveCommand.CanExecute(null));
        Assert.False(_viewModel.AddRuleCommand.CanExecute(null));
        Assert.False(_viewModel.CanRestoreDefaults);
    }

    [Fact]
    public void Load_ReadFails_ShowsErrorAndCannotSave()
    {
        // Arrange
        File.WriteAllText(RulesPath, "not json");

        // Act
        _viewModel.Load();

        // Assert
        var (title, message, icon) = Assert.Single(_dialogs.Messages);
        Assert.Equal("Послуги", title);
        Assert.StartsWith($"Не вдалося прочитати список послуг:\n{RulesPath}: ", message);
        Assert.Equal(MessageBoxImage.Error, icon);
        Assert.Empty(_viewModel.Rules);
        Assert.False(_viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void AddRuleCommand_AddsEmptyRowAtEnd()
    {
        // Arrange
        _viewModel.Load();

        // Act
        _viewModel.AddRuleCommand.Execute(null);

        // Assert
        Assert.Equal(5, _viewModel.Rules.Count);
        Assert.Equal((string.Empty, string.Empty), (_viewModel.Rules[4].Name, _viewModel.Rules[4].Keys));
    }

    [Fact]
    public void RemoveRuleCommand_Row_RemovesIt()
    {
        // Arrange
        _viewModel.Load();

        // Act
        _viewModel.RemoveRuleCommand.Execute(_viewModel.Rules[1]);

        // Assert
        Assert.Equal(["Газ", "Вода", ""], Names);
    }

    [Fact]
    public void MoveRuleUpCommand_Row_SwapsItWithPrevious()
    {
        // Arrange
        _viewModel.Load();

        // Act
        _viewModel.MoveRuleUpCommand.Execute(_viewModel.Rules[2]);

        // Assert
        Assert.Equal(["Газ", "Вода", "Квартплата", ""], Names);
    }

    [Fact]
    public void MoveRuleDownCommand_Row_SwapsItWithNext()
    {
        // Arrange
        _viewModel.Load();

        // Act
        _viewModel.MoveRuleDownCommand.Execute(_viewModel.Rules[0]);

        // Assert
        Assert.Equal(["Квартплата", "Газ", "Вода", ""], Names);
    }

    [Fact]
    public void MoveCommands_EdgeRows_CannotMovePastListEnds()
    {
        // Arrange
        _viewModel.Load();
        var first = _viewModel.Rules[0];
        var last = _viewModel.Rules[^1];

        // Act
        _viewModel.MoveRuleUpCommand.Execute(first);
        _viewModel.MoveRuleDownCommand.Execute(last);

        // Assert
        Assert.False(_viewModel.MoveRuleUpCommand.CanExecute(first));
        Assert.False(_viewModel.MoveRuleDownCommand.CanExecute(last));
        Assert.True(_viewModel.MoveRuleUpCommand.CanExecute(last));
        Assert.Equal(["Газ", "Квартплата", "Вода", ""], Names);
    }

    [Fact]
    public void ItemCommands_NotARow_AreIgnored()
    {
        // Arrange
        _viewModel.Load();

        // Act
        _viewModel.RemoveRuleCommand.Execute(new ServiceRuleRow { Name = "Газ", Keys = "Нафтогаз України" });
        _viewModel.MoveRuleUpCommand.Execute(null);

        // Assert
        Assert.Equal(["Газ", "Квартплата", "Вода", ""], Names);
    }

    [Fact]
    public void SaveCommand_EditedRows_SavesSplitKeysAndClosesWindow()
    {
        // Arrange
        _viewModel.Load();
        _viewModel.Rules[2].Keys = " За воду ;; Водоканал; ";
        // The new service goes into the blank row the window opens with
        _viewModel.Rules[3].Name = "  Інтернет ";
        _viewModel.Rules[3].Keys = "Воля";

        // Act
        _viewModel.SaveCommand.Execute(null);

        // Assert
        Assert.Equal([("Вода", "За воду|Водоканал"), ("Інтернет", "Воля")], ReadSavedRules()[2..]);
        Assert.Equal([true], _closeRequests);
    }

    [Fact]
    public void SaveCommand_BlankRow_IsDropped()
    {
        // Arrange
        _viewModel.Load();
        _viewModel.AddRuleCommand.Execute(null);
        _viewModel.Rules[3].Keys = " ; ";
        _viewModel.Rules[0].Name = "Газопостачання";

        // Act
        _viewModel.SaveCommand.Execute(null);

        // Assert
        Assert.Equal(["Газопостачання", "Квартплата", "Вода"], ReadSavedRules().Select(rule => rule.Name));
        Assert.Equal([true], _closeRequests);
    }

    [Theory]
    [InlineData("Інтернет", " ; ")]
    [InlineData(" ", "Воля")]
    public void SaveCommand_RowMissingNameOrKey_WarnsAndKeepsWindowOpen(string name, string keys)
    {
        // Arrange
        _viewModel.Load();
        var savedJson = File.ReadAllText(RulesPath);
        _viewModel.Rules[3].Name = name;
        _viewModel.Rules[3].Keys = keys;

        // Act
        _viewModel.SaveCommand.Execute(null);

        // Assert
        Assert.Equal([("Послуги", "Кожна послуга повинна мати назву та хоча б одне ключове слово.", MessageBoxImage.Warning)], _dialogs.Messages);
        Assert.Equal(savedJson, File.ReadAllText(RulesPath));
        Assert.Empty(_closeRequests);
    }

    [Fact]
    public void SaveCommand_SaveFails_ShowsErrorAndKeepsWindowOpen()
    {
        // Arrange: a folder in place of the file makes writing it fail
        _viewModel.Load();
        _viewModel.Rules[0].Name = "Газопостачання";
        File.Delete(RulesPath);
        Directory.CreateDirectory(RulesPath);

        // Act
        _viewModel.SaveCommand.Execute(null);

        // Assert
        var (_, message, icon) = Assert.Single(_dialogs.Messages);
        Assert.StartsWith("Не вдалося зберегти список послуг:\n", message);
        Assert.Equal(MessageBoxImage.Error, icon);
        Assert.Empty(_closeRequests);
    }

    [Fact]
    public void CanRestoreDefaults_DefaultList_IsFalse()
    {
        // Act
        LoadDefaultList();

        // Assert
        Assert.False(_viewModel.CanRestoreDefaults);
        Assert.False(_viewModel.RestoreDefaultsCommand.CanExecute(null));
    }

    [Fact]
    public void CanRestoreDefaults_OtherList_IsTrue()
    {
        // Act
        _viewModel.Load();

        // Assert
        Assert.True(_viewModel.CanRestoreDefaults);
        Assert.True(_viewModel.RestoreDefaultsCommand.CanExecute(null));
    }

    [Fact]
    public void CanRestoreDefaults_DefaultListWithBlankRowAndOtherSpacing_IsFalse()
    {
        // Arrange
        LoadDefaultList();
        var index = ServiceRecognitionService.DefaultRules.ToList().FindIndex(rule => rule.Keys.Count > 1);

        // Act
        _viewModel.AddRuleCommand.Execute(null);
        _viewModel.Rules[index].Keys = $" {string.Join(" ;", ServiceRecognitionService.DefaultRules[index].Keys)};";

        // Assert
        Assert.False(_viewModel.CanRestoreDefaults);
    }

    [Fact]
    public void CanRestoreDefaults_RowTyped_FollowsTheText()
    {
        // Arrange
        LoadDefaultList();

        // Act
        _viewModel.Rules[0].Name = "Інтернет";
        var canRestoreAfterChange = _viewModel.CanRestoreDefaults;
        _viewModel.Rules[0].Name = ServiceRecognitionService.DefaultRules[0].Name;

        // Assert
        Assert.True(canRestoreAfterChange);
        Assert.False(_viewModel.CanRestoreDefaults);
    }

    [Fact]
    public void RestoreDefaultsCommand_ShowsDefaultListWithoutSaving()
    {
        // Arrange
        _viewModel.Load();
        var savedJson = File.ReadAllText(RulesPath);

        // Act
        _viewModel.RestoreDefaultsCommand.Execute(null);

        // Assert
        Assert.Equal(ServiceRecognitionService.DefaultRules.Select(rule => rule.Name), Names);
        Assert.False(_viewModel.CanRestoreDefaults);
        Assert.Equal(savedJson, File.ReadAllText(RulesPath));
        Assert.Empty(_closeRequests);
    }

    [Fact]
    public void RestoreDefaultsCommand_UnreadableFile_LetsSaveDefaultList()
    {
        // Arrange
        File.WriteAllText(RulesPath, "not json");
        _viewModel.Load();
        var canRestoreUnreadable = _viewModel.CanRestoreDefaults;

        // Act
        _viewModel.RestoreDefaultsCommand.Execute(null);
        _viewModel.SaveCommand.Execute(null);

        // Assert
        Assert.True(canRestoreUnreadable);
        Assert.Equal(ServiceRecognitionService.DefaultRules.Select(rule => rule.Name), ReadSavedRules().Select(rule => rule.Name));
        Assert.Equal([true], _closeRequests);
    }

    [Fact]
    public void SaveCommand_AfterLoad_CannotExecute()
    {
        // Act
        _viewModel.Load();

        // Assert
        Assert.False(_viewModel.HasChanges);
        Assert.False(_viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void SaveCommand_RowTyped_CanExecuteUntilReverted()
    {
        // Arrange
        _viewModel.Load();

        // Act
        _viewModel.Rules[0].Keys = "Нафтогаз";
        var canSaveAfterChange = _viewModel.SaveCommand.CanExecute(null);
        _viewModel.Rules[0].Keys = "Плата за спожитий газ;Нафтогаз України ";

        // Assert
        Assert.True(canSaveAfterChange);
        Assert.False(_viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void SaveCommand_BlankRowAdded_CannotExecuteUntilFilled()
    {
        // Arrange
        _viewModel.Load();

        // Act
        _viewModel.AddRuleCommand.Execute(null);
        var canSaveBlankRow = _viewModel.SaveCommand.CanExecute(null);
        _viewModel.Rules[^1].Name = "Інтернет";

        // Assert
        Assert.False(canSaveBlankRow);
        Assert.True(_viewModel.SaveCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("move")]
    [InlineData("restore")]
    public void SaveCommand_ListChanged_CanExecute(string change)
    {
        // Arrange
        _viewModel.Load();

        // Act
        switch (change)
        {
            case "remove": _viewModel.RemoveRuleCommand.Execute(_viewModel.Rules[0]); break;
            case "move": _viewModel.MoveRuleDownCommand.Execute(_viewModel.Rules[0]); break;
            default: _viewModel.RestoreDefaultsCommand.Execute(null); break;
        }

        // Assert
        Assert.True(_viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void SaveCommand_HandEditedFileWithExtraSpaces_CannotExecuteUntilChanged()
    {
        // Arrange
        File.WriteAllText(RulesPath, "[{\"name\": \" Газ \", \"keys\": [\" Нафтогаз \", \"Плата за газ\"]}]");

        // Act
        _viewModel.Load();

        // Assert
        Assert.False(_viewModel.SaveCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(false, "Створити файл JSON")]
    [InlineData(true, "Відкрити файл JSON")]
    public void OpenFileText_AfterLoad_SaysWhetherFileIsCreatedOrOpened(bool hasFile, string expected)
    {
        // Arrange
        if (!hasFile)
        {
            File.Delete(RulesPath);
        }

        // Act
        _viewModel.Load();

        // Assert
        Assert.Equal(expected, _viewModel.OpenFileText);
    }

    [Fact]
    public void OpenFileText_UnreadableFile_OffersToOpenIt()
    {
        // Arrange
        File.WriteAllText(RulesPath, "not json");

        // Act
        _viewModel.Load();

        // Assert
        Assert.Equal("Відкрити файл JSON", _viewModel.OpenFileText);
    }

    [Fact]
    public void OpenFileCommand_NoFile_CreatesItOpensItAndClosesWindow()
    {
        // Arrange
        LoadDefaultList();

        // Act
        _viewModel.OpenFileCommand.Execute(null);

        // Assert
        Assert.Equal([RulesPath], _dialogs.OpenedFiles);
        Assert.Equal(ServiceRecognitionService.DefaultRules.Select(rule => rule.Name), ReadSavedRules().Select(rule => rule.Name));
        Assert.Equal([false], _closeRequests);
    }

    [Fact]
    public void OpenFileCommand_UnsavedChangesKept_DoesNotOpenFile()
    {
        // Arrange
        _viewModel.Load();
        _viewModel.Rules[0].Name = "Газопостачання";
        _dialogs.ConfirmAnswer = false;

        // Act
        _viewModel.OpenFileCommand.Execute(null);

        // Assert
        Assert.Single(_dialogs.Confirmations);
        Assert.Empty(_dialogs.OpenedFiles);
        Assert.Empty(_closeRequests);
    }

    [Fact]
    public void CloseCommand_RequestsClose()
    {
        // Act
        _viewModel.CloseCommand.Execute(null);

        // Assert
        Assert.Equal([false], _closeRequests);
    }

    [Fact]
    public void ConfirmDiscard_NoChanges_AllowsClosingWithoutAsking()
    {
        // Arrange
        _viewModel.Load();

        // Act
        var canClose = _viewModel.ConfirmDiscard();

        // Assert
        Assert.True(canClose);
        Assert.Empty(_dialogs.Confirmations);
    }

    [Fact]
    public void ConfirmDiscard_UnsavedChanges_AsksWithVerbButtons()
    {
        // Arrange
        _viewModel.Load();
        _viewModel.RemoveRuleCommand.Execute(_viewModel.Rules[0]);

        // Act
        var canCloseBeforeAsking = _viewModel.CanClose;
        _viewModel.ConfirmDiscard();

        // Assert
        Assert.False(canCloseBeforeAsking);
        Assert.Equal(
            [("Послуги", "Зміни в списку послуг не збережено. Закрити вікно без збереження?", "Закрити", "Повернутися")],
            _dialogs.Confirmations);
    }

    [Fact]
    public void ConfirmDiscard_ChangesDiscarded_AllowsClosingWithoutSavingOrAskingAgain()
    {
        // Arrange
        _viewModel.Load();
        var savedJson = File.ReadAllText(RulesPath);
        _viewModel.RemoveRuleCommand.Execute(_viewModel.Rules[0]);
        _dialogs.ConfirmAnswer = true;

        // Act
        var canClose = _viewModel.ConfirmDiscard();
        _viewModel.ConfirmDiscard();

        // Assert
        Assert.True(canClose);
        Assert.Single(_dialogs.Confirmations);
        Assert.Equal(savedJson, File.ReadAllText(RulesPath));
    }

    [Fact]
    public void ConfirmDiscard_ClosingCancelled_KeepsWindowAndChanges()
    {
        // Arrange
        _viewModel.Load();
        _viewModel.RemoveRuleCommand.Execute(_viewModel.Rules[0]);
        _dialogs.ConfirmAnswer = false;

        // Act
        var canClose = _viewModel.ConfirmDiscard();

        // Assert
        Assert.False(canClose);
        Assert.Equal(["Квартплата", "Вода", ""], Names);
        Assert.False(_viewModel.CanClose);
    }

    [Fact]
    public void SaveCommand_Saved_ClosesWithoutAsking()
    {
        // Arrange
        _viewModel.Load();
        _viewModel.Rules[0].Name = "Газопостачання";

        // Act
        _viewModel.SaveCommand.Execute(null);
        var canClose = _viewModel.ConfirmDiscard();

        // Assert
        Assert.True(canClose);
        Assert.Empty(_dialogs.Confirmations);
        Assert.Equal([true], _closeRequests);
    }
}
