import { existsSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { rm } from 'node:fs/promises';
import { join } from 'node:path';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { RenameEntry } from '../../src/models/RenameEntry';
import type { RenameOptions } from '../../src/models/RenameOptions';
import { RenameService } from '../../src/services/RenameService';
import { ServiceRecognitionService } from '../../src/services/ServiceRecognitionService';
import { TempDirectory } from '../testUtilities/TempDirectory';
import { TestFiles } from '../testUtilities/TestFiles';

const electricityText = 'За електроенергію. Період: 01 квітня 2026 - 30 квітня 2026';
// No period in it, so it takes the one of the other receipts.
const waterText = 'За воду та каналізацію';

const readDefaultRules = () => Promise.resolve(ServiceRecognitionService.DefaultRules);

function createEntry(oldName: string, newName: string, period: RenameEntry['period'] = null): RenameEntry {
  return { oldName, newName, period };
}

// The Recycle Bin is replaced by a function that deletes the file at once, so recycling is checked
// without touching the real one.
describe('RenameService', () => {
  let temp: TempDirectory;
  let outputPath: string;
  const recycleFile = vi.fn((path: string) => rm(path));

  beforeEach(() => {
    temp = new TempDirectory();
    outputPath = temp.combine('output');
    recycleFile.mockClear();
  });

  afterEach(() => {
    temp.dispose();
  });

  function createOptions({ deleteSource = false, createSubfolder = false } = {}): RenameOptions {
    return {
      outputPath,
      deleteSource,
      createSubfolder,
      namingPattern: 'YYYY.MM',
      fallbackPeriod: { year: 2025, month: 12 }
    };
  }

  it('getRenameEntries_RecognizedPdf_ReturnsServiceNameAndPeriod', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);

    // Act
    const entries = await RenameService.getRenameEntries(path, readDefaultRules);

    // Assert
    expect(entries).toEqual([createEntry(path, 'Електроенергія.pdf', { year: 2026, month: 4 })]);
  });

  it('getRenameEntries_UnrecognizedPdf_ReturnsEmptyNewName', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), 'Оплата за інтернет');

    // Act
    const entries = await RenameService.getRenameEntries(path, readDefaultRules);

    // Assert
    expect(entries).toHaveLength(1);
    expect(entries[0].newName).toBe('');
  });

  it('getRenameEntries_Archive_FillsMissingPeriodWithCommonOne', async () => {
    // Arrange
    const path = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['electricity.pdf', await TestFiles.createPdf(electricityText)],
      ['water.pdf', await TestFiles.createPdf(waterText)],
      ['broken.pdf', TestFiles.text('not a pdf')]
    );

    // Act
    const entries = await RenameService.getRenameEntries(path, readDefaultRules);

    // Assert
    expect(entries[1].newName).toBe('Вода та каналізація.pdf');
    expect(entries[1].period).toEqual({ year: 2026, month: 4 });
    expect(entries[2].newName).toBe('');
  });

  it('getRenameEntries_UnsupportedPath_ReturnsEmpty', async () => {
    // Arrange
    const path = temp.combine('missing.pdf');

    // Act
    const entries = await RenameService.getRenameEntries(path, readDefaultRules);

    // Assert
    expect(entries).toEqual([]);
  });

  it('getRenameEntries_GivenRules_RecognizesWithThem', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), 'Оплата за інтернет');
    const readRules = () => Promise.resolve([{ name: 'Інтернет', keys: ['за інтернет'] }]);

    // Act
    const entries = await RenameService.getRenameEntries(path, readRules);

    // Assert
    expect(entries[0].newName).toBe('Інтернет.pdf');
  });

  it('getRenameEntries_NoReceipts_DoesNotReadRules', async () => {
    // Arrange
    const readRules = vi.fn(() => Promise.reject(new Error('broken rules')));

    // Act
    const entries = await RenameService.getRenameEntries(temp.combine('missing.pdf'), readRules);

    // Assert
    expect(entries).toEqual([]);
    expect(readRules).not.toHaveBeenCalled();
  });

  it('rename_SinglePdf_CopiesUnderNewNameAndKeepsSource', async () => {
    // Arrange
    const input = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    const entries = [createEntry(input, '2026.04 Електроенергія.pdf')];

    // Act
    const result = await RenameService.rename(input, createOptions(), entries, recycleFile);

    // Assert
    expect(result.renamedCount).toBe(1);
    expect(result.totalCount).toBe(1);
    expect(result.targetDirectory).toBe(outputPath);
    expect(existsSync(join(outputPath, '2026.04 Електроенергія.pdf'))).toBe(true);
    expect(existsSync(input)).toBe(true);
  });

  it('rename_CreateSubfolder_WritesIntoPeriodSubfolder', async () => {
    // Arrange
    const input = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    const entries = [createEntry(input, 'Електроенергія.pdf', { year: 2026, month: 4 })];

    // Act
    const result = await RenameService.rename(input, createOptions({ createSubfolder: true }), entries, recycleFile);

    // Assert
    expect(result.targetDirectory).toBe(join(outputPath, '2026.04 Квітень'));
    expect(existsSync(join(result.targetDirectory, 'Електроенергія.pdf'))).toBe(true);
  });

  it('rename_UnsafeName_ReplacesInvalidCharsAndAddsExtension', async () => {
    // Arrange
    const input = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    const entries = [createEntry(input, ' Газ:доставка ')];

    // Act
    await RenameService.rename(input, createOptions(), entries, recycleFile);

    // Assert
    expect(existsSync(join(outputPath, 'Газ_доставка.pdf'))).toBe(true);
  });

  it('rename_ExistingTargetFile_AddsIndexInsteadOfOverwriting', async () => {
    // Arrange
    const input = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    mkdirSync(outputPath);
    writeFileSync(join(outputPath, 'Газ.pdf'), 'existing');
    const entries = [createEntry(input, 'Газ.pdf')];

    // Act
    await RenameService.rename(input, createOptions(), entries, recycleFile);

    // Assert
    expect(readFileSync(join(outputPath, 'Газ.pdf'), 'utf8')).toBe('existing');
    expect(existsSync(join(outputPath, 'Газ (2).pdf'))).toBe(true);
  });

  it('rename_ArchiveWithUnrecognizedPdf_SkipsItAndKeepsSource', async () => {
    // Arrange
    const input = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['a/electricity.pdf', await TestFiles.createPdf(electricityText)],
      ['b/unknown.pdf', await TestFiles.createPdf('Оплата за інтернет')]
    );
    const entries = [createEntry('a/electricity.pdf', 'Електроенергія.pdf'), createEntry('b/unknown.pdf', '')];

    // Act
    const result = await RenameService.rename(input, createOptions({ deleteSource: true }), entries, recycleFile);

    // Assert
    expect(result.renamedCount).toBe(1);
    expect(result.totalCount).toBe(2);
    expect(result.sourceDeleted).toBe(false);
    expect(recycleFile).not.toHaveBeenCalled();
    expect(existsSync(input)).toBe(true);
    expect(readdirSync(outputPath)).toHaveLength(1);
  });

  it('rename_ArchiveWithOtherFiles_KeepsSource', async () => {
    // Arrange
    const input = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['electricity.pdf', await TestFiles.createPdf(electricityText)],
      ['readme.txt', TestFiles.text('not a receipt')]
    );
    const entries = [createEntry('electricity.pdf', 'Електроенергія.pdf')];

    // Act
    const result = await RenameService.rename(input, createOptions({ deleteSource: true }), entries, recycleFile);

    // Assert
    expect(result.renamedCount).toBe(1);
    expect(result.sourceHasOtherFiles).toBe(true);
    expect(result.sourceDeleted).toBe(false);
    expect(recycleFile).not.toHaveBeenCalled();
    expect(existsSync(input)).toBe(true);
  });

  it('rename_ArchiveSameNamesInDifferentFolders_KeepsBoth', async () => {
    // Arrange
    const input = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['a/receipt.pdf', await TestFiles.createPdf(electricityText)],
      ['b/receipt.pdf', await TestFiles.createPdf(electricityText)]
    );
    const entries = [createEntry('a/receipt.pdf', 'Електроенергія.pdf'), createEntry('b/receipt.pdf', 'Електроенергія.pdf')];

    // Act
    const result = await RenameService.rename(input, createOptions(), entries, recycleFile);

    // Assert
    expect(result.renamedCount).toBe(2);
    expect(existsSync(join(outputPath, 'Електроенергія.pdf'))).toBe(true);
    expect(existsSync(join(outputPath, 'Електроенергія (2).pdf'))).toBe(true);
  });

  it('rename_AllRenamedAndDeleteSource_RecyclesSource', async () => {
    // Arrange
    const input = await TestFiles.writeZip(temp.combine('receipts.zip'), [
      'electricity.pdf',
      await TestFiles.createPdf(electricityText)
    ]);
    const entries = [createEntry('electricity.pdf', 'Електроенергія.pdf')];

    // Act
    const result = await RenameService.rename(input, createOptions({ deleteSource: true }), entries, recycleFile);

    // Assert
    expect(result.sourceDeleted).toBe(true);
    expect(recycleFile).toHaveBeenCalledWith(input);
    expect(existsSync(input)).toBe(false);
  });

  it('rename_RecyclingFails_ReportsSourceNotDeleted', async () => {
    // Arrange
    const input = await TestFiles.writePdf(temp.combine('receipt.pdf'), electricityText);
    const entries = [createEntry(input, 'Електроенергія.pdf')];
    const failingRecycleFile = vi.fn(() => Promise.reject(new Error('The file is in use.')));

    // Act
    const result = await RenameService.rename(input, createOptions({ deleteSource: true }), entries, failingRecycleFile);

    // Assert
    expect(result.renamedCount).toBe(1);
    expect(result.sourceDeleted).toBe(false);
    expect(existsSync(input)).toBe(true);
  });
});
