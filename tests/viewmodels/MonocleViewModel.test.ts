import { rmSync, writeFileSync } from 'node:fs';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { UiLanguage } from '../../src/models/UiLanguage';
import { ReceiptPeriodService } from '../../src/services/ReceiptPeriodService';
import { MonocleViewModel } from '../../src/viewmodels/MonocleViewModel';
import { TempDirectory } from '../testUtilities/TempDirectory';
import { TestApi } from '../testUtilities/TestApi';
import { TestFiles } from '../testUtilities/TestFiles';

const electricityText = 'За електроенергію. Період: 01 квітня 2026 - 30 квітня 2026';

// TestApi stands in for dialogs, message boxes and the Recycle Bin, so every command can run here.
describe('MonocleViewModel', () => {
  let temp: TempDirectory;
  let api: TestApi;
  let viewModel: MonocleViewModel;

  beforeEach(() => {
    temp = new TempDirectory();
    api = new TestApi();
    viewModel = new MonocleViewModel(api);
  });

  afterEach(() => {
    temp.dispose();
  });

  function recordPropertyChanges(): string[] {
    const changes: string[] = [];
    viewModel.addPropertyChangedListener(propertyName => changes.push(propertyName));

    return changes;
  }

  async function setInputPath(path: string): Promise<void> {
    viewModel.inputPath = path;
    await viewModel.inputLoaded;
  }

  async function setOutputPath(path: string): Promise<void> {
    viewModel.outputPath = path;
    await viewModel.outputChecked;
  }

  it('newViewModel_HasDefaults', () => {
    // Assert
    expect(viewModel.namingPattern).toBe('YYYY.MM');
    expect(viewModel.previewItems).toEqual([]);
    expect(viewModel.previewCountText).toBe('0 файлів');
    expect(viewModel.renameButtonText).toBe('Почати перейменування');
    expect(viewModel.renameCommand.canExecute()).toBe(false);
  });

  it('inputPath_RecognizedPdf_BuildsPreview', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);

    // Act
    await setInputPath(path);

    // Assert
    expect(viewModel.previewItems.map(item => item.newName)).toEqual(['2026.04 Електроенергія.pdf']);
    expect(viewModel.renameButtonText).toBe('Перейменувати 1 файл');
  });

  it('inputPath_NoPeriodInReceipt_UsesPreviousMonth', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), 'За електроенергію');
    const fallback = ReceiptPeriodService.getFallbackPeriod(new Date());
    const fallbackText = `${fallback.year}.${String(fallback.month).padStart(2, '0')}`;

    // Act
    await setInputPath(path);

    // Assert
    expect(viewModel.previewItems.map(item => item.newName)).toEqual([`${fallbackText} Електроенергія.pdf`]);
  });

  it('inputPath_Archive_CountsOnlyRecognizedReceipts', async () => {
    // Arrange
    const path = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['electricity.pdf', await TestFiles.createPdf(electricityText)],
      ['gas.pdf', await TestFiles.createPdf('Плата за спожитий газ')],
      ['unknown.pdf', await TestFiles.createPdf('Оплата за інтернет')]
    );

    // Act
    await setInputPath(path);

    // Assert
    expect(viewModel.previewItems).toHaveLength(3);
    expect(viewModel.previewItems[2].newName).toBe('');
    expect(viewModel.renameButtonText).toBe('Перейменувати 2 файли');
  });

  it('previewCountText_Archive_CountsAllReceipts', async () => {
    // Arrange
    const path = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['electricity.pdf', await TestFiles.createPdf(electricityText)],
      ['unknown.pdf', await TestFiles.createPdf('Оплата за інтернет')]
    );

    // Act
    await setInputPath(path);

    // Assert
    expect(viewModel.previewCountText).toBe('2 файли');
  });

  it('inputPath_UnsupportedFile_ShowsStartRenaming', async () => {
    // Arrange
    const path = temp.combine('notes.txt');
    writeFileSync(path, 'text');

    // Act
    await setInputPath(path);

    // Assert
    expect(viewModel.previewItems).toEqual([]);
    expect(viewModel.renameButtonText).toBe('Почати перейменування');
  });

  it('inputPath_ChangedWhileReading_KeepsNewerInput', async () => {
    // Arrange
    const slowPath = await TestFiles.writeZip(temp.combine('receipts.zip'), [
      'electricity.pdf',
      await TestFiles.createPdf(electricityText)
    ]);

    // Act
    viewModel.inputPath = slowPath;
    const slowLoad = viewModel.inputLoaded;
    await setInputPath(temp.combine('missing.pdf'));
    await slowLoad;

    // Assert
    expect(viewModel.previewItems).toEqual([]);
    expect(viewModel.renameButtonText).toBe('Почати перейменування');
  });

  it('inputPath_BrokenServiceRules_ShowsError', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    api.serviceRulesError = 'services.json: Unexpected token';

    // Act
    await setInputPath(path);

    // Assert
    expect(api.messages).toEqual([
      { kind: 'error', title: 'Послуги', message: 'Не вдалося прочитати список послуг:\nservices.json: Unexpected token' }
    ]);
    expect(viewModel.previewItems).toEqual([]);
    expect(viewModel.renameCommand.canExecute()).toBe(false);
  });

  it('reloadInputCommand_ServiceRulesChanged_RecognizesAgain', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), 'Оплата за інтернет');
    await setInputPath(path);
    api.serviceRules = [{ name: 'Інтернет', keys: ['за інтернет'] }];

    // Act
    await viewModel.reloadInputCommand.execute();

    // Assert
    expect(viewModel.previewItems.map(item => item.newName)).toEqual([expect.stringMatching(/ Інтернет\.pdf$/)]);
  });

  it('inputPath_Set_RaisesPropertyChanged', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    const changes = recordPropertyChanges();

    // Act
    await setInputPath(path);

    // Assert
    expect(changes).toEqual(expect.arrayContaining(['inputPath', 'previewItems', 'previewCountText', 'renameButtonText']));
  });

  it('namingPattern_Set_IsSanitized', () => {
    // Act
    viewModel.namingPattern = 'mm-yyyy abc';

    // Assert
    expect(viewModel.namingPattern).toBe('MM-YYYY ');
  });

  it('namingPattern_Set_UpdatesPreview', async () => {
    // Arrange
    await setInputPath(await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText));
    const changes = recordPropertyChanges();

    // Act
    viewModel.namingPattern = 'MM';

    // Assert
    expect(viewModel.previewItems.map(item => item.newName)).toEqual(['04 Електроенергія.pdf']);
    expect(changes).toEqual(expect.arrayContaining(['namingPattern', 'previewItems']));
  });

  it('outputPath_ExistingFolder_RaisesPropertyChanged', async () => {
    // Arrange
    const changes = recordPropertyChanges();

    // Act
    await setOutputPath(temp.path);

    // Assert
    expect(viewModel.outputPath).toBe(temp.path);
    expect(viewModel.outputFolderExists).toBe(true);
    expect(changes).toEqual(['outputPath', 'outputFolderExists']);
  });

  it('deleteSource_Set_RaisesPropertyChanged', () => {
    // Arrange
    const changes = recordPropertyChanges();

    // Act
    viewModel.deleteSource = true;

    // Assert
    expect(viewModel.deleteSource).toBe(true);
    expect(changes).toEqual(['deleteSource']);
  });

  it('createSubfolder_Set_RaisesPropertyChanged', () => {
    // Arrange
    const changes = recordPropertyChanges();

    // Act
    viewModel.createSubfolder = true;

    // Assert
    expect(viewModel.createSubfolder).toBe(true);
    expect(changes).toEqual(['createSubfolder']);
  });

  it('renameCommand_MissingOutputFolder_CannotExecute', async () => {
    // Arrange
    await setInputPath(await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText));
    await setOutputPath(temp.combine('missing'));

    // Act
    const canExecute = viewModel.renameCommand.canExecute();

    // Assert
    expect(canExecute).toBe(false);
  });

  it('renameCommand_SupportedInputAndExistingOutput_CanExecute', async () => {
    // Arrange
    await setInputPath(await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText));
    await setOutputPath(temp.path);

    // Act
    const canExecute = viewModel.renameCommand.canExecute();

    // Assert
    expect(canExecute).toBe(true);
  });

  it('renameCommand_AllRenamed_ShowsSummary', async () => {
    // Arrange
    await setInputPath(await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText));
    await setOutputPath(temp.path);

    // Act
    await viewModel.renameCommand.execute();

    // Assert
    expect(api.messages).toEqual([
      {
        kind: 'info',
        title: 'Результат перейменування',
        message: `Перейменовано файлів: 1 з 1.\nПапка призначення: ${temp.path}`
      }
    ]);
  });

  it('renameCommand_DeleteSource_ReportsItAndStopsOfferingIt', async () => {
    // Arrange
    const input = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    await setInputPath(input);
    await setOutputPath(temp.path);
    viewModel.deleteSource = true;

    // Act
    await viewModel.renameCommand.execute();

    // Assert
    expect(api.recycledPaths).toEqual([input]);
    expect(api.messages[0].message).toContain('Вхідний файл видалено.');
    expect(viewModel.renameButtonText).toBe('Почати перейменування');
    expect(viewModel.renameCommand.canExecute()).toBe(false);
  });

  it('renameCommand_SourceGone_ShowsError', async () => {
    // Arrange
    const input = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    await setInputPath(input);
    await setOutputPath(temp.path);
    rmSync(input);

    // Act
    await viewModel.renameCommand.execute();

    // Assert
    expect(api.messages).toHaveLength(1);
    expect(api.messages[0].kind).toBe('error');
    expect(api.messages[0].message).toMatch(/^Помилка перейменування:\n/);
    expect(viewModel.isRenaming).toBe(false);
  });

  it('browseInputCommand_ChosenFile_SetsInputPath', async () => {
    // Arrange
    api.chosenInputFile = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);

    // Act
    await viewModel.browseInputCommand.execute();

    // Assert
    expect(viewModel.inputPath).toBe(api.chosenInputFile);
    expect(viewModel.previewItems).toHaveLength(1);
  });

  it('dropInputCommand_Path_SetsInputPath', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);

    // Act
    await viewModel.dropInputCommand.execute(path);

    // Assert
    expect(viewModel.inputPath).toBe(path);
    expect(viewModel.previewItems).toHaveLength(1);
  });

  it('dropInputCommand_NotAPath_IsIgnored', async () => {
    // Act
    await viewModel.dropInputCommand.execute(42);

    // Assert
    expect(viewModel.inputPath).toBe('');
  });

  it('newViewModel_IsUkrainian', () => {
    // Assert
    expect(viewModel.language).toBe(UiLanguage.Ukrainian);
    expect(viewModel.text.MenuFile).toBe('&Файл');
  });

  it('setLanguageCommand_English_TranslatesTexts', async () => {
    // Arrange
    await setInputPath(
      await TestFiles.writeZip(
        temp.combine('receipts.zip'),
        ['electricity.pdf', await TestFiles.createPdf(electricityText)],
        ['gas.pdf', await TestFiles.createPdf('Плата за спожитий газ')]
      )
    );
    const changes = recordPropertyChanges();

    // Act
    viewModel.setLanguageCommand.execute(UiLanguage.English);

    // Assert
    expect(viewModel.language).toBe(UiLanguage.English);
    expect(viewModel.text.MenuFile).toBe('&File');
    expect(viewModel.previewCountText).toBe('2 files');
    expect(viewModel.renameButtonText).toBe('Rename 2 files');
    expect(changes).toEqual(expect.arrayContaining(['text', 'renameButtonText']));
  });

  it('setLanguageCommand_English_KeepsUkrainianFileNames', async () => {
    // Arrange
    await setInputPath(await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText));

    // Act
    viewModel.setLanguageCommand.execute(UiLanguage.English);

    // Assert
    expect(viewModel.previewItems.map(item => item.newName)).toEqual(['2026.04 Електроенергія.pdf']);
  });

  it('setLanguageCommand_NotALanguage_IsIgnored', () => {
    // Act
    viewModel.setLanguageCommand.execute('English');

    // Assert
    expect(viewModel.language).toBe(UiLanguage.Ukrainian);
  });
});
