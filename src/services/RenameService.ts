import { constants, existsSync } from 'node:fs';
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises';
import { join, parse } from 'node:path';
import JSZip from 'jszip';
import type { ReceiptDocument } from '../models/ReceiptDocument';
import type { RenameEntry } from '../models/RenameEntry';
import type { RenameOptions } from '../models/RenameOptions';
import type { RenameResult } from '../models/RenameResult';
import type { ServiceRule } from '../models/ServiceRule';
import { NamingPatternService } from './NamingPatternService';
import { ReceiptPeriodService } from './ReceiptPeriodService';
import { ReceiptSourceService } from './ReceiptSourceService';
import { ServiceRecognitionService } from './ServiceRecognitionService';

const pdfExtension = ReceiptSourceService.PdfExtension;
const invalidCharReplacement = '_';

// Characters Windows does not allow in file names: control characters and <>:"/\|?*
const invalidFileNameCharsRegex = /[\u0000-\u001f<>:"/\\|?*]/g;

// Sends a file to the Recycle Bin; in the app this is Electron's shell.trashItem.
export type RecycleFile = (path: string) => Promise<void>;

// Reads the service rules; in the app they come from the user's file, which may have been edited since the last read.
export type ReadServiceRules = () => Promise<readonly ServiceRule[]>;

export class RenameService {
  // Reads the receipts and builds the rename preview: new names and periods.
  static async getRenameEntries(inputPath: string, readRules: ReadServiceRules): Promise<RenameEntry[]> {
    const receipts = await ReceiptSourceService.read(inputPath);
    // Without receipts the rules are not read, so a path typed key by key does not report a broken rules file each time.
    const rules = receipts.length === 0 ? [] : await readRules();
    const entries = receipts.map(receipt => RenameService.createRenameEntry(receipt, rules));
    ReceiptPeriodService.fillMissingPeriods(entries);

    return entries;
  }

  // Builds a rename entry from the service and period recognized in a single receipt.
  private static createRenameEntry(receipt: ReceiptDocument, rules: readonly ServiceRule[]): RenameEntry {
    if (receipt.text === null) {
      return { oldName: receipt.name, newName: '', period: null };
    }

    const serviceName = ServiceRecognitionService.recognize(receipt.text, rules);

    return {
      oldName: receipt.name,
      newName: serviceName === null ? '' : serviceName + pdfExtension,
      period: ReceiptPeriodService.parse(receipt.text)
    };
  }

  // Writes the recognized receipts under their new names and recycles the source when it is safe.
  static async rename(
    inputPath: string,
    options: RenameOptions,
    entries: readonly RenameEntry[],
    recycleFile: RecycleFile
  ): Promise<RenameResult> {
    const targetDirectory = RenameService.getTargetDirectory(options, entries);
    await mkdir(targetDirectory, { recursive: true });

    const { renamedCount, hasOtherFiles } = ReceiptSourceService.isArchive(inputPath)
      ? await RenameService.writeFromArchive(inputPath, entries, targetDirectory)
      : { renamedCount: await RenameService.writeSinglePdf(inputPath, entries, targetDirectory), hasOtherFiles: false };

    // Keep the source if some PDFs were not renamed or it has other files, otherwise they would be lost.
    const canDeleteSource = options.deleteSource && renamedCount === entries.length && !hasOtherFiles;
    const sourceDeleted = canDeleteSource && (await RenameService.tryDeleteSource(inputPath, recycleFile));

    // totalCount is the number of receipts shown in the preview, not what ended up on disk,
    // so a receipt lost on the way keeps the source from being deleted.
    return {
      renamedCount,
      totalCount: entries.length,
      sourceDeleted,
      sourceHasOtherFiles: hasOtherFiles,
      targetDirectory
    };
  }

  // Returns the output folder, or its period subfolder when one is requested.
  private static getTargetDirectory(options: RenameOptions, entries: readonly RenameEntry[]): string {
    if (!options.createSubfolder) {
      return options.outputPath;
    }

    const commonPeriod = ReceiptPeriodService.getCommonPeriod(entries);
    const subfolderName = NamingPatternService.getSubfolderName(options.namingPattern, commonPeriod, options.fallbackPeriod);

    return join(options.outputPath, subfolderName);
  }

  // Extracts the recognized PDFs, matched by full path so equally named ones in different folders do not clash.
  private static async writeFromArchive(
    archivePath: string,
    entries: readonly RenameEntry[],
    targetDirectory: string
  ): Promise<{ renamedCount: number; hasOtherFiles: boolean }> {
    const archive = await JSZip.loadAsync(await readFile(archivePath));
    let renamedCount = 0;

    for (const entry of entries.filter(RenameService.isRecognized)) {
      const zipEntry = archive.file(entry.oldName);

      if (zipEntry === null) {
        continue;
      }

      // The 'wx' flag fails instead of overwriting, should a file appear after the unique path was chosen.
      await writeFile(RenameService.getTargetPath(targetDirectory, entry), await zipEntry.async('uint8array'), {
        flag: 'wx'
      });
      renamedCount++;
    }

    const hasOtherFiles = Object.values(archive.files).some(
      entry => !entry.dir && !ReceiptSourceService.isPdf(entry.name)
    );

    return { renamedCount, hasOtherFiles };
  }

  // Copies a single PDF to the target folder under its new name, if it was recognized.
  private static async writeSinglePdf(
    pdfPath: string,
    entries: readonly RenameEntry[],
    targetDirectory: string
  ): Promise<number> {
    const entry = entries.find(RenameService.isRecognized);

    if (entry === undefined) {
      return 0;
    }

    await copyFile(pdfPath, RenameService.getTargetPath(targetDirectory, entry), constants.COPYFILE_EXCL);

    return 1;
  }

  // Checks whether the receipt was recognized, as only recognized ones get a new name.
  private static isRecognized(entry: RenameEntry): boolean {
    return entry.newName.trim() !== '';
  }

  // Builds a safe target path for the new name that does not overwrite existing files.
  private static getTargetPath(targetDirectory: string, entry: RenameEntry): string {
    return RenameService.getUniquePath(targetDirectory, RenameService.toSafeFileName(entry.newName));
  }

  // Sends the source to the Recycle Bin and reports whether it is actually gone.
  private static async tryDeleteSource(inputPath: string, recycleFile: RecycleFile): Promise<boolean> {
    try {
      await recycleFile(inputPath);
    } catch {
      // A failure shows below: the file is still there.
    }

    return !existsSync(inputPath);
  }

  // Replaces characters not allowed in file names and makes sure the name ends with ".pdf".
  private static toSafeFileName(name: string): string {
    const safeName = name.trim().replace(invalidFileNameCharsRegex, invalidCharReplacement);

    return safeName.toLowerCase().endsWith(pdfExtension) ? safeName : safeName + pdfExtension;
  }

  // Adds an index like " (2)" to the file name until it does not clash with an existing file.
  private static getUniquePath(directory: string, fileName: string): string {
    const { name, ext } = parse(fileName);
    let path = join(directory, fileName);

    for (let index = 2; existsSync(path); index++) {
      path = join(directory, `${name} (${index})${ext}`);
    }

    return path;
  }
}
