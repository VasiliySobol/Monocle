import { statSync } from 'node:fs';
import { readFile } from 'node:fs/promises';
import JSZip from 'jszip';
import { getDocument, VerbosityLevel } from 'pdfjs-dist/legacy/build/pdf.mjs';
import type { ReceiptDocument } from '../models/ReceiptDocument';

const pageSeparator = '\n';

export class ReceiptSourceService {
  static readonly PdfExtension = '.pdf';
  static readonly ZipExtension = '.zip';

  // Checks that the path points to an existing PDF or ZIP file.
  static isSupported(path: string): boolean {
    if (!ReceiptSourceService.isFile(path)) {
      return false;
    }

    return ReceiptSourceService.isArchive(path) || ReceiptSourceService.isPdf(path);
  }

  // Checks whether the path has the ZIP extension.
  static isArchive(path: string): boolean {
    return ReceiptSourceService.hasExtension(path, ReceiptSourceService.ZipExtension);
  }

  // Checks whether the path has the PDF extension.
  static isPdf(path: string): boolean {
    return ReceiptSourceService.hasExtension(path, ReceiptSourceService.PdfExtension);
  }

  // Compares the path extension with the given one, ignoring case.
  private static hasExtension(path: string, extension: string): boolean {
    return path.toLowerCase().endsWith(extension);
  }

  // Checks that the path points to an existing file; a path the system cannot parse, e.g. one in quotes, is no file.
  private static isFile(path: string): boolean {
    if (path.trim() === '') {
      return false;
    }

    try {
      return statSync(path, { throwIfNoEntry: false })?.isFile() ?? false;
    } catch {
      return false;
    }
  }

  // Reads the receipts from a single PDF, or from every PDF inside a ZIP archive.
  static async read(path: string): Promise<ReceiptDocument[]> {
    if (!ReceiptSourceService.isSupported(path)) {
      return [];
    }

    return ReceiptSourceService.isArchive(path)
      ? ReceiptSourceService.readArchive(path)
      : [await ReceiptSourceService.readPdf(path)];
  }

  // Reads a single PDF file from disk as a receipt.
  private static async readPdf(path: string): Promise<ReceiptDocument> {
    // pdf.js refuses a Node Buffer, so the bytes are copied into a plain Uint8Array.
    return { name: path, text: await ReceiptSourceService.tryReadText(async () => new Uint8Array(await readFile(path))) };
  }

  // Reads every PDF in the archive, an unreadable PDF does not stop the others.
  private static async readArchive(archivePath: string): Promise<ReceiptDocument[]> {
    try {
      const archive = await JSZip.loadAsync(await readFile(archivePath));
      const documents: ReceiptDocument[] = [];

      for (const entry of Object.values(archive.files)) {
        if (ReceiptSourceService.isPdf(entry.name)) {
          documents.push({
            name: entry.name,
            text: await ReceiptSourceService.tryReadText(() => entry.async('uint8array'))
          });
        }
      }

      return documents;
    } catch {
      return [];
    }
  }

  // Extracts the text of all PDF pages, or returns null when the PDF cannot be read.
  private static async tryReadText(readBytes: () => Promise<Uint8Array>): Promise<string | null> {
    try {
      const loadingTask = getDocument({ data: await readBytes(), verbosity: VerbosityLevel.ERRORS });

      try {
        const document = await loadingTask.promise;
        const pages: string[] = [];

        for (let pageNumber = 1; pageNumber <= document.numPages; pageNumber++) {
          const { items } = await (await document.getPage(pageNumber)).getTextContent();

          // pdf.js gives the page as text runs and marks the runs that end a line.
          pages.push(items.map(item => ('str' in item ? item.str + (item.hasEOL ? '\n' : '') : '')).join(''));
        }

        return pages.join(pageSeparator);
      } finally {
        await loadingTask.destroy();
      }
    } catch {
      return null;
    }
  }
}
