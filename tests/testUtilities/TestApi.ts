import { statSync } from 'node:fs';
import { rm } from 'node:fs/promises';
import type { FileFilter, MessageKind, MonocleApi } from '../../src/api/MonocleApi';
import type { RenameEntry } from '../../src/models/RenameEntry';
import type { RenameOptions } from '../../src/models/RenameOptions';
import type { RenameResult } from '../../src/models/RenameResult';
import type { ServiceRule } from '../../src/models/ServiceRule';
import { ReceiptSourceService } from '../../src/services/ReceiptSourceService';
import { RenameService } from '../../src/services/RenameService';
import { ServiceRecognitionService } from '../../src/services/ServiceRecognitionService';

// Stands in for the preload bridge: runs the services right in the test, as the main process does behind IPC,
// and records the dialogs, links and recycled files instead of showing or touching anything real.
export class TestApi implements MonocleApi {
  readonly messages: Array<{ kind: MessageKind; title: string; message: string }> = [];
  readonly confirmations: Array<{ title: string; message: string; buttons: string[] }> = [];
  // What the user answers to every confirmation: true for its confirm button.
  confirmAnswer = true;
  readonly openedLinks: string[] = [];
  readonly recycledPaths: string[] = [];
  chosenInputFile: string | null = null;
  chosenOutputFolder: string | null = null;
  isWindowClosed = false;
  // The rules the user's file would hold; while serviceRulesError is set, reading and saving them fail with it.
  serviceRules: ServiceRule[] = [...ServiceRecognitionService.DefaultRules];
  serviceRulesError: string | null = null;
  // Saving the rules or opening their file creates it.
  hasServiceRulesFile = false;
  isServiceRulesFileOpened = false;

  isSupported(path: string): Promise<boolean> {
    return Promise.resolve(ReceiptSourceService.isSupported(path));
  }

  getRenameEntries(inputPath: string): Promise<RenameEntry[]> {
    return RenameService.getRenameEntries(inputPath, () => this.getServiceRules());
  }

  getServiceRules(): Promise<ServiceRule[]> {
    return this.serviceRulesError === null
      ? Promise.resolve(this.serviceRules)
      : Promise.reject(new Error(this.serviceRulesError));
  }

  saveServiceRules(rules: ServiceRule[]): Promise<void> {
    if (this.serviceRulesError !== null) {
      return Promise.reject(new Error(this.serviceRulesError));
    }

    this.serviceRules = rules;
    this.hasServiceRulesFile = true;

    return Promise.resolve();
  }

  serviceRulesFileExists(): Promise<boolean> {
    return Promise.resolve(this.hasServiceRulesFile);
  }

  openServiceRulesFile(): Promise<void> {
    this.hasServiceRulesFile = true;
    this.isServiceRulesFileOpened = true;

    return Promise.resolve();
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

  confirm(title: string, message: string, confirmButton: string, cancelButton: string): Promise<boolean> {
    this.confirmations.push({ title, message, buttons: [confirmButton, cancelButton] });

    return Promise.resolve(this.confirmAnswer);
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
