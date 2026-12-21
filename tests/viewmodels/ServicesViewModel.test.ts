import { beforeEach, describe, expect, it } from 'vitest';
import { UiLanguage } from '../../src/models/UiLanguage';
import { ServiceRecognitionService } from '../../src/services/ServiceRecognitionService';
import { ServicesViewModel } from '../../src/viewmodels/ServicesViewModel';
import { TestApi } from '../testUtilities/TestApi';

// TestApi stands in for the rules file and the message boxes, so every command can run here.
describe('ServicesViewModel', () => {
  let api: TestApi;
  let viewModel: ServicesViewModel;

  beforeEach(() => {
    api = new TestApi();
    api.serviceRules = [
      { name: 'Газ', keys: ['Плата за спожитий газ', 'Нафтогаз України'] },
      { name: 'Квартплата', keys: ['ОСББ 33 квартал'] },
      { name: 'Вода', keys: ['За воду'] }
    ];
    viewModel = new ServicesViewModel(api, UiLanguage.Ukrainian);
  });

  function getNames(): string[] {
    return viewModel.rules.map(rule => rule.name);
  }

  function getRow(index: number): { name: string; keys: string } {
    const { name, keys } = viewModel.rules[index];

    return { name, keys };
  }

  async function loadDefaultList(): Promise<void> {
    api.serviceRules = [...ServiceRecognitionService.DefaultRules];
    await viewModel.load();
  }

  it('text_FollowsGivenLanguage', () => {
    // Arrange
    const englishViewModel = new ServicesViewModel(api, UiLanguage.English);

    // Act
    const title = englishViewModel.text.ServicesTitle;

    // Assert
    expect(title).toBe('Services');
  });

  it('load_ShowsRulesWithKeysOnOneLineAndBlankRowForNewService', async () => {
    // Act
    await viewModel.load();

    // Assert
    expect(getRow(0)).toEqual({ name: 'Газ', keys: 'Плата за спожитий газ; Нафтогаз України' });
    expect(getNames()).toEqual(['Газ', 'Квартплата', 'Вода', '']);
    expect(getRow(3)).toEqual({ name: '', keys: '' });
    // The blank row is not saved, so it is no change
    expect(viewModel.hasChanges).toBe(false);
  });

  it('newViewModel_CannotSaveOrAddBeforeLoad', () => {
    // Assert
    expect(viewModel.saveCommand.canExecute()).toBe(false);
    expect(viewModel.addRuleCommand.canExecute()).toBe(false);
  });

  it('load_ReadFails_ShowsErrorAndCannotSave', async () => {
    // Arrange
    api.serviceRulesError = 'services.json: Unexpected token';

    // Act
    await viewModel.load();

    // Assert
    expect(api.messages).toEqual([
      { kind: 'error', title: 'Послуги', message: 'Не вдалося прочитати список послуг:\nservices.json: Unexpected token' }
    ]);
    expect(viewModel.rules).toEqual([]);
    expect(viewModel.saveCommand.canExecute()).toBe(false);
  });

  it('addRuleCommand_AddsEmptyRowAtEnd', async () => {
    // Arrange
    await viewModel.load();

    // Act
    viewModel.addRuleCommand.execute();

    // Assert
    expect(viewModel.rules).toHaveLength(5);
    expect(getRow(4)).toEqual({ name: '', keys: '' });
  });

  it('removeRuleCommand_Row_RemovesIt', async () => {
    // Arrange
    await viewModel.load();

    // Act
    viewModel.removeRuleCommand.execute(viewModel.rules[1]);

    // Assert
    expect(getNames()).toEqual(['Газ', 'Вода', '']);
  });

  it('moveRuleUpCommand_Row_SwapsItWithPrevious', async () => {
    // Arrange
    await viewModel.load();

    // Act
    viewModel.moveRuleUpCommand.execute(viewModel.rules[2]);

    // Assert
    expect(getNames()).toEqual(['Газ', 'Вода', 'Квартплата', '']);
  });

  it('moveRuleDownCommand_Row_SwapsItWithNext', async () => {
    // Arrange
    await viewModel.load();

    // Act
    viewModel.moveRuleDownCommand.execute(viewModel.rules[0]);

    // Assert
    expect(getNames()).toEqual(['Квартплата', 'Газ', 'Вода', '']);
  });

  it('moveCommands_EdgeRows_CannotMovePastListEnds', async () => {
    // Arrange
    await viewModel.load();
    const first = viewModel.rules[0];
    const last = viewModel.rules[viewModel.rules.length - 1];

    // Act
    viewModel.moveRuleUpCommand.execute(first);
    viewModel.moveRuleDownCommand.execute(last);

    // Assert
    expect(viewModel.moveRuleUpCommand.canExecute(first)).toBe(false);
    expect(viewModel.moveRuleDownCommand.canExecute(last)).toBe(false);
    expect(viewModel.moveRuleUpCommand.canExecute(last)).toBe(true);
    expect(getNames()).toEqual(['Газ', 'Квартплата', 'Вода', '']);
  });

  it('itemCommands_NotARow_AreIgnored', async () => {
    // Arrange
    await viewModel.load();

    // Act
    viewModel.removeRuleCommand.execute({ name: 'Газ', keys: 'Нафтогаз України' });
    viewModel.moveRuleUpCommand.execute(undefined);

    // Assert
    expect(getNames()).toEqual(['Газ', 'Квартплата', 'Вода', '']);
  });

  it('saveCommand_EditedRows_SavesSplitKeysAndClosesWindow', async () => {
    // Arrange
    await viewModel.load();
    viewModel.rules[2].keys = ' За воду ;; Водоканал; ';
    // The new service goes into the blank row the window opens with
    viewModel.rules[3].name = '  Інтернет ';
    viewModel.rules[3].keys = 'Воля';

    // Act
    await viewModel.saveCommand.execute();

    // Assert
    expect(api.serviceRules.slice(2)).toEqual([
      { name: 'Вода', keys: ['За воду', 'Водоканал'] },
      { name: 'Інтернет', keys: ['Воля'] }
    ]);
    expect(api.isWindowClosed).toBe(true);
  });

  it('saveCommand_BlankRow_IsDropped', async () => {
    // Arrange
    await viewModel.load();
    viewModel.addRuleCommand.execute();
    viewModel.rules[3].keys = ' ; ';

    // Act
    await viewModel.saveCommand.execute();

    // Assert
    expect(api.serviceRules.map(rule => rule.name)).toEqual(['Газ', 'Квартплата', 'Вода']);
    expect(api.isWindowClosed).toBe(true);
  });

  it.each([
    { name: 'Інтернет', keys: ' ; ' },
    { name: ' ', keys: 'Воля' }
  ])('saveCommand_RowMissingNameOrKey_WarnsAndKeepsWindowOpen ($name, $keys)', async ({ name, keys }) => {
    // Arrange
    await viewModel.load();
    const savedRules = api.serviceRules;
    viewModel.addRuleCommand.execute();
    viewModel.rules[3].name = name;
    viewModel.rules[3].keys = keys;

    // Act
    await viewModel.saveCommand.execute();

    // Assert
    expect(api.messages).toEqual([
      { kind: 'warning', title: 'Послуги', message: 'Кожна послуга повинна мати назву та хоча б одне ключове слово.' }
    ]);
    expect(api.serviceRules).toBe(savedRules);
    expect(api.isWindowClosed).toBe(false);
  });

  it('saveCommand_SaveFails_ShowsErrorAndKeepsWindowOpen', async () => {
    // Arrange
    await viewModel.load();
    api.serviceRulesError = 'EPERM: operation not permitted';

    // Act
    await viewModel.saveCommand.execute();

    // Assert
    expect(api.messages[0].kind).toBe('error');
    expect(api.messages[0].message).toBe('Не вдалося зберегти список послуг:\nEPERM: operation not permitted');
    expect(api.isWindowClosed).toBe(false);
  });

  it('canRestoreDefaults_BeforeLoad_IsFalse', () => {
    // Assert
    expect(viewModel.canRestoreDefaults).toBe(false);
    expect(viewModel.restoreDefaultsCommand.canExecute()).toBe(false);
  });

  it('canRestoreDefaults_DefaultList_IsFalse', async () => {
    // Act
    await loadDefaultList();

    // Assert
    expect(viewModel.canRestoreDefaults).toBe(false);
  });

  it('canRestoreDefaults_OtherList_IsTrue', async () => {
    // Act
    await viewModel.load();

    // Assert
    expect(viewModel.canRestoreDefaults).toBe(true);
    expect(viewModel.restoreDefaultsCommand.canExecute()).toBe(true);
  });

  it('canRestoreDefaults_DefaultListWithBlankRowAndOtherSpacing_IsFalse', async () => {
    // Arrange
    await loadDefaultList();

    const index = ServiceRecognitionService.DefaultRules.findIndex(rule => rule.keys.length > 1);
    const keys = ServiceRecognitionService.DefaultRules[index].keys;

    // Act
    viewModel.addRuleCommand.execute();
    viewModel.rules[index].keys = ` ${keys.join(' ;')};`;

    // Assert
    expect(viewModel.canRestoreDefaults).toBe(false);
  });

  it('row_Typed_ReportsChangeWithoutShowingListAgain', async () => {
    // Arrange
    await loadDefaultList();
    const changes: string[] = [];
    viewModel.addPropertyChangedListener(propertyName => changes.push(propertyName));

    // Act
    viewModel.rules[0].name = 'Інтернет';
    const canRestoreAfterChange = viewModel.canRestoreDefaults;
    viewModel.rules[0].name = ServiceRecognitionService.DefaultRules[0].name;

    // Assert
    expect(canRestoreAfterChange).toBe(true);
    expect(viewModel.canRestoreDefaults).toBe(false);
    expect(changes).toEqual(['hasChanges', 'canRestoreDefaults', 'hasChanges', 'canRestoreDefaults']);
  });

  it('saveCommand_AfterLoad_CannotExecute', async () => {
    // Act
    await viewModel.load();

    // Assert
    expect(viewModel.hasChanges).toBe(false);
    expect(viewModel.saveCommand.canExecute()).toBe(false);
  });

  it('saveCommand_RowTyped_CanExecuteUntilReverted', async () => {
    // Arrange
    await viewModel.load();

    // Act
    viewModel.rules[0].keys = 'Нафтогаз';
    const canSaveAfterChange = viewModel.saveCommand.canExecute();
    viewModel.rules[0].keys = 'Плата за спожитий газ;Нафтогаз України ';

    // Assert
    expect(canSaveAfterChange).toBe(true);
    expect(viewModel.saveCommand.canExecute()).toBe(false);
  });

  it('saveCommand_BlankRowAdded_CannotExecuteUntilFilled', async () => {
    // Arrange
    await viewModel.load();

    // Act
    viewModel.addRuleCommand.execute();
    const canSaveBlankRow = viewModel.saveCommand.canExecute();
    viewModel.rules[3].name = 'Інтернет';

    // Assert
    expect(canSaveBlankRow).toBe(false);
    expect(viewModel.saveCommand.canExecute()).toBe(true);
  });

  it.each([
    { change: 'remove', act: (model: ServicesViewModel) => model.removeRuleCommand.execute(model.rules[0]) },
    { change: 'move', act: (model: ServicesViewModel) => model.moveRuleDownCommand.execute(model.rules[0]) },
    { change: 'restore', act: (model: ServicesViewModel) => model.restoreDefaultsCommand.execute() }
  ])('saveCommand_ListChanged_CanExecute ($change)', async ({ act }) => {
    // Arrange
    await viewModel.load();

    // Act
    act(viewModel);

    // Assert
    expect(viewModel.saveCommand.canExecute()).toBe(true);
  });

  it('saveCommand_HandEditedFileWithExtraSpaces_CannotExecuteUntilChanged', async () => {
    // Arrange
    api.serviceRules = [{ name: ' Газ ', keys: [' Нафтогаз ', 'Плата за газ'] }];

    // Act
    await viewModel.load();

    // Assert
    expect(viewModel.saveCommand.canExecute()).toBe(false);
  });

  it('restoreDefaultsCommand_ShowsDefaultListWithoutSaving', async () => {
    // Arrange
    await viewModel.load();
    const savedRules = api.serviceRules;

    // Act
    viewModel.restoreDefaultsCommand.execute();

    // Assert
    expect(getNames()).toEqual(ServiceRecognitionService.DefaultRules.map(rule => rule.name));
    expect(viewModel.canRestoreDefaults).toBe(false);
    expect(api.serviceRules).toBe(savedRules);
    expect(api.isWindowClosed).toBe(false);
  });

  it('restoreDefaultsCommand_UnreadableFile_LetsSaveDefaultList', async () => {
    // Arrange
    api.serviceRulesError = 'services.json: Unexpected token';
    await viewModel.load();
    const canRestoreUnreadable = viewModel.canRestoreDefaults;
    api.serviceRulesError = null;

    // Act
    viewModel.restoreDefaultsCommand.execute();
    await viewModel.saveCommand.execute();

    // Assert
    expect(canRestoreUnreadable).toBe(true);
    expect(api.serviceRules).toEqual(ServiceRecognitionService.DefaultRules);
    expect(api.isWindowClosed).toBe(true);
  });

  it('openFileText_BeforeLoad_IsEmpty', () => {
    // Assert
    expect(viewModel.openFileText).toBe('');
  });

  it.each([
    { hasFile: false, expected: 'Створити файл JSON' },
    { hasFile: true, expected: 'Відкрити файл JSON' }
  ])('openFileText_AfterLoad_SaysWhetherFileIsCreatedOrOpened ($hasFile)', async ({ hasFile, expected }) => {
    // Arrange
    api.hasServiceRulesFile = hasFile;

    // Act
    await viewModel.load();

    // Assert
    expect(viewModel.openFileText).toBe(expected);
  });

  it('openFileText_UnreadableFile_OffersToOpenIt', async () => {
    // Arrange
    api.hasServiceRulesFile = true;
    api.serviceRulesError = 'services.json: Unexpected token';

    // Act
    await viewModel.load();

    // Assert
    expect(viewModel.openFileText).toBe('Відкрити файл JSON');
  });

  it('openFileCommand_OpensFileAndClosesWindow', async () => {
    // Act
    await viewModel.openFileCommand.execute();

    // Assert
    expect(api.isServiceRulesFileOpened).toBe(true);
    expect(api.isWindowClosed).toBe(true);
  });

  it('closeCommand_NoChanges_ClosesWithoutAsking', async () => {
    // Arrange
    await viewModel.load();

    // Act
    await viewModel.closeCommand.execute();

    // Assert
    expect(api.confirmations).toEqual([]);
    expect(api.isWindowClosed).toBe(true);
  });

  it('closeCommand_UnsavedChanges_AsksBeforeClosing', async () => {
    // Arrange
    await viewModel.load();
    viewModel.removeRuleCommand.execute(viewModel.rules[0]);

    // Act
    const canCloseBeforeAsking = viewModel.canClose;
    await viewModel.closeCommand.execute();

    // Assert
    expect(canCloseBeforeAsking).toBe(false);
    expect(api.confirmations).toEqual([
      {
        title: 'Послуги',
        message: 'Зміни в списку послуг не збережено. Закрити вікно без збереження?',
        buttons: ['Закрити', 'Повернутися']
      }
    ]);
  });

  it('closeCommand_ChangesDiscarded_ClosesWithoutSaving', async () => {
    // Arrange
    await viewModel.load();
    const savedRules = api.serviceRules;
    viewModel.removeRuleCommand.execute(viewModel.rules[0]);
    api.confirmAnswer = true;

    // Act
    await viewModel.closeCommand.execute();

    // Assert
    expect(api.isWindowClosed).toBe(true);
    expect(api.serviceRules).toBe(savedRules);
    // The window then closes through the title bar's close button too, without asking again
    expect(viewModel.canClose).toBe(true);
  });

  it('closeCommand_ClosingCancelled_KeepsWindowAndChanges', async () => {
    // Arrange
    await viewModel.load();
    viewModel.removeRuleCommand.execute(viewModel.rules[0]);
    api.confirmAnswer = false;

    // Act
    await viewModel.closeCommand.execute();

    // Assert
    expect(api.isWindowClosed).toBe(false);
    expect(getNames()).toEqual(['Квартплата', 'Вода', '']);
    expect(viewModel.canClose).toBe(false);
  });

  it('openFileCommand_UnsavedChangesKept_DoesNotOpenFile', async () => {
    // Arrange
    await viewModel.load();
    viewModel.rules[0].name = 'Газопостачання';
    api.confirmAnswer = false;

    // Act
    await viewModel.openFileCommand.execute();

    // Assert
    expect(api.confirmations).toHaveLength(1);
    expect(api.isServiceRulesFileOpened).toBe(false);
    expect(api.isWindowClosed).toBe(false);
  });

  it('saveCommand_Saved_ClosesWithoutAsking', async () => {
    // Arrange
    await viewModel.load();
    viewModel.rules[0].name = 'Газопостачання';

    // Act
    await viewModel.saveCommand.execute();

    // Assert
    expect(api.confirmations).toEqual([]);
    expect(viewModel.canClose).toBe(true);
    expect(api.isWindowClosed).toBe(true);
  });
});
