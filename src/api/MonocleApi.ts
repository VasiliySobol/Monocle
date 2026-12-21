import type { RenameEntry } from '../models/RenameEntry';
import type { RenameOptions } from '../models/RenameOptions';
import type { RenameResult } from '../models/RenameResult';
import type { ServiceRule } from '../models/ServiceRule';

// A file type choice of the open file dialog.
export interface FileFilter {
  name: string;
  extensions: string[];
}

// The icon of a message box.
export type MessageKind = 'info' | 'warning' | 'error';

// What the preload script gives the views as window.monocle. The views run sandboxed, without access to files
// or dialogs, so each call that needs them is sent over IPC to the main process.
export interface MonocleApi {
  isSupported(path: string): Promise<boolean>;
  getRenameEntries(inputPath: string): Promise<RenameEntry[]>;
  rename(inputPath: string, options: RenameOptions, entries: RenameEntry[]): Promise<RenameResult>;
  // The rules from the user's file, or the default ones while there is no file.
  getServiceRules(): Promise<ServiceRule[]>;
  saveServiceRules(rules: ServiceRule[]): Promise<void>;
  serviceRulesFileExists(): Promise<boolean>;
  // Opens the rules file in the program Windows associates with JSON, writing the default rules first if there is none.
  openServiceRulesFile(): Promise<void>;
  directoryExists(path: string): Promise<boolean>;
  // Resolves to the chosen path, or null when the dialog is cancelled.
  chooseInputFile(title: string, filters: FileFilter[]): Promise<string | null>;
  chooseOutputFolder(title: string): Promise<string | null>;
  showMessage(kind: MessageKind, title: string, message: string): Promise<void>;
  // Asks a question with two buttons; resolves to true when the confirm button is chosen, false on the cancel one.
  confirm(title: string, message: string, confirmButton: string, cancelButton: string): Promise<boolean>;
  openLink(url: string): Promise<void>;
  closeWindow(): void;
  getPathForFile(file: File): string;
  // Listens for view model commands the main process runs, such as those of its menu items.
  onCommand(listener: (command: string, parameter?: unknown) => void): void;
}

export const IpcChannel = {
  IsSupported: 'monocle:is-supported',
  GetRenameEntries: 'monocle:get-rename-entries',
  Rename: 'monocle:rename',
  GetServiceRules: 'monocle:get-service-rules',
  SaveServiceRules: 'monocle:save-service-rules',
  ServiceRulesFileExists: 'monocle:service-rules-file-exists',
  OpenServiceRulesFile: 'monocle:open-service-rules-file',
  DirectoryExists: 'monocle:directory-exists',
  ChooseInputFile: 'monocle:choose-input-file',
  ChooseOutputFolder: 'monocle:choose-output-folder',
  ShowMessage: 'monocle:show-message',
  Confirm: 'monocle:confirm',
  OpenLink: 'monocle:open-link',
  Command: 'monocle:command'
} as const;

// What an IPC handler returns. Electron prefixes the message of an error a handler throws,
// so the handler catches it and passes the message on unchanged.
export type IpcResult<T> = { value: T } | { error: string };
