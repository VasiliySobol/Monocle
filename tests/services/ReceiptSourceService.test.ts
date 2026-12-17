import { writeFileSync } from 'node:fs';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { ReceiptSourceService } from '../../src/services/ReceiptSourceService';
import { TempDirectory } from '../testUtilities/TempDirectory';
import { TestFiles } from '../testUtilities/TestFiles';

describe('ReceiptSourceService', () => {
  let temp: TempDirectory;

  beforeEach(() => {
    temp = new TempDirectory();
  });

  afterEach(() => {
    temp.dispose();
  });

  it.each([
    { path: 'receipt.pdf', expected: true },
    { path: 'RECEIPT.PDF', expected: true },
    { path: 'receipt.zip', expected: false },
    { path: 'receipt', expected: false }
  ])('isPdf_ChecksExtensionIgnoringCase ("$path")', ({ path, expected }) => {
    // Act
    const isPdf = ReceiptSourceService.isPdf(path);

    // Assert
    expect(isPdf).toBe(expected);
  });

  it.each([
    { path: 'receipts.zip', expected: true },
    { path: 'Receipts.ZIP', expected: true },
    { path: 'receipts.pdf', expected: false }
  ])('isArchive_ChecksExtensionIgnoringCase ("$path")', ({ path, expected }) => {
    // Act
    const isArchive = ReceiptSourceService.isArchive(path);

    // Assert
    expect(isArchive).toBe(expected);
  });

  it('isSupported_ExistingPdf_ReturnsTrue', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), 'Receipt');

    // Act
    const isSupported = ReceiptSourceService.isSupported(path);

    // Assert
    expect(isSupported).toBe(true);
  });

  it('isSupported_ExistingZip_ReturnsTrue', async () => {
    // Arrange
    const path = await TestFiles.writeZip(temp.combine('receipts.zip'));

    // Act
    const isSupported = ReceiptSourceService.isSupported(path);

    // Assert
    expect(isSupported).toBe(true);
  });

  it.each(['', '   ', 'missing.pdf'])('isSupported_MissingFile_ReturnsFalse ("%s")', fileName => {
    // Arrange
    const path = fileName.trim() === '' ? fileName : temp.combine(fileName);

    // Act
    const isSupported = ReceiptSourceService.isSupported(path);

    // Assert
    expect(isSupported).toBe(false);
  });

  it('isSupported_OtherExtension_ReturnsFalse', () => {
    // Arrange
    const path = temp.combine('notes.txt');
    writeFileSync(path, 'text');

    // Act
    const isSupported = ReceiptSourceService.isSupported(path);

    // Assert
    expect(isSupported).toBe(false);
  });

  it('read_Pdf_ReturnsOneDocumentWithText', async () => {
    // Arrange
    const path = await TestFiles.writePdf(temp.combine('receipt.pdf'), 'За електроенергію');

    // Act
    const documents = await ReceiptSourceService.read(path);

    // Assert
    expect(documents).toHaveLength(1);
    expect(documents[0].name).toBe(path);
    expect(documents[0].text).toContain('За електроенергію');
  });

  it('read_Archive_ReturnsOnlyPdfsWithFullNames', async () => {
    // Arrange
    const path = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['gas.pdf', await TestFiles.createPdf('Газ')],
      ['2026/water.pdf', await TestFiles.createPdf('Вода')],
      ['readme.txt', TestFiles.text('not a receipt')]
    );

    // Act
    const documents = await ReceiptSourceService.read(path);

    // Assert
    expect(documents.map(document => document.name)).toEqual(['gas.pdf', '2026/water.pdf']);
    expect(documents[1].text).toContain('Вода');
  });

  it('read_ArchiveWithBrokenPdf_ReturnsItWithoutText', async () => {
    // Arrange
    const path = await TestFiles.writeZip(
      temp.combine('receipts.zip'),
      ['broken.pdf', TestFiles.text('not a pdf')],
      ['gas.pdf', await TestFiles.createPdf('Газ')]
    );

    // Act
    const documents = await ReceiptSourceService.read(path);

    // Assert
    expect(documents).toHaveLength(2);
    expect(documents[0].text).toBeNull();
    expect(documents[1].text).not.toBeNull();
  });

  it('read_BrokenArchive_ReturnsEmpty', async () => {
    // Arrange
    const path = temp.combine('broken.zip');
    writeFileSync(path, 'not a zip');

    // Act
    const documents = await ReceiptSourceService.read(path);

    // Assert
    expect(documents).toEqual([]);
  });

  it('read_UnsupportedPath_ReturnsEmpty', async () => {
    // Arrange
    const path = temp.combine('missing.pdf');

    // Act
    const documents = await ReceiptSourceService.read(path);

    // Assert
    expect(documents).toEqual([]);
  });
});
