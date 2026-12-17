import { writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import JSZip from 'jszip';
import PDFDocument from 'pdfkit';

export class TestFiles {
  // Standard 14 fonts have no Cyrillic glyphs, so a system TrueType font is embedded instead.
  private static readonly FontPath = join(process.env.WINDIR ?? 'C:\\Windows', 'Fonts', 'arial.ttf');

  static createPdf(text: string): Promise<Uint8Array> {
    return new Promise((resolve, reject) => {
      const document = new PDFDocument({ size: 'A4' });
      const chunks: Buffer[] = [];

      document.on('data', (chunk: Buffer) => chunks.push(chunk));
      document.on('end', () => resolve(new Uint8Array(Buffer.concat(chunks))));
      document.on('error', reject);

      // One line, as a wrapped line would split the keys the services look for.
      document.font(TestFiles.FontPath).fontSize(12).text(text, 25, 100, { lineBreak: false });
      document.end();
    });
  }

  static async writePdf(path: string, text: string): Promise<string> {
    await writeFile(path, await TestFiles.createPdf(text));

    return path;
  }

  static async writeZip(path: string, ...entries: Array<[entryName: string, content: Uint8Array]>): Promise<string> {
    const archive = new JSZip();

    // Only the given entries: JSZip would otherwise add an entry for each folder in the names.
    for (const [entryName, content] of entries) {
      archive.file(entryName, content, { createFolders: false });
    }

    await writeFile(path, await archive.generateAsync({ type: 'uint8array' }));

    return path;
  }

  static text(value: string): Uint8Array {
    return new TextEncoder().encode(value);
  }
}
