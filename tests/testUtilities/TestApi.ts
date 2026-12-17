import { statSync } from 'node:fs';
import { rm } from 'node:fs/promises';
import type { FileFilter, MessageKind, MonocleApi } from '../../src/api/MonocleApi';
import type { RenameEntry } from '../../src/models/RenameEntry';
import type { RenameOptions } from '../../src/models/RenameOptions';
import type { RenameResult } from '../../src/models/RenameResult';
import { ReceiptSourceService } from '../../src/services/ReceiptSourceService';
import { RenameService } from '../../src/services/RenameService';

// Stands in for the preload bridge: runs the services right in the test, as the main process does behind IPC,
// and records the dialogs, links and recycled files instead of showing or touching anything real.
export class TestApi implements MonocleApi {
  readonly messages: Array<{ kind: MessageKind; title: string; message: string }> = [];
  readonly openedLinks: string[] = [];
  readonly recycledPaths: string[] = [];
  chosenInputFile: string | null = null;
  chosenOutputFolder: string | null = null;
  isWindowClosed = false;

  isSupported(path: string): Promise<boolean> {
    return Promise.resolve(ReceiptSourceService.isSupported(path));
  }

  getRenameEntries(inputPath: string): Promise<RenameEntry[]> {
    return RenameService.getRenameEntries(inputPath);
  }

  // The source is deleted outright, so the test can check it is gone without filling the Recycle Bin.
  rename(inputPath: string, options: RenameOptions, entries: RenameEntry[]): Promise<RenameResult> {
    return RenameService.rename(inputPath, options, entries, async path => {
      this.recycledPaths.push(path);
      await rm(path);
    });
  }

  directoryExists(path: string): Promise<boolean> {
    return Promise.resolve(statSync(path, { throwIfNoEntry: false })?.isDirectory() ?? false);
  }

  chooseInputFile(_title: string, _filters: FileFilter[]): Promise<string | null> {
    return Promise.resolve(this.chosenInputFile);
  }

  chooseOutputFolder(_title: string): Promise<string | null> {
    return Promise.resolve(this.chosenOutputFolder);
  }

  showMessage(kind: MessageKind, title: string, message: string): Promise<void> {
    this.messages.push({ kind, title, message });

    return Promise.resolve();
  }

  openLink(url: string): Promise<void> {
    this.openedLinks.push(url);

    return Promise.resolve();
  }

  closeWindow(): void {
    this.isWindowClosed = true;
  }

  getPathForFile(file: File): string {
    return file.name;
  }

  onCommand(): void {}
}
