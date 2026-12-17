import { statSync } from 'node:fs';
import { BrowserWindow, dialog, ipcMain, shell, type IpcMainInvokeEvent } from 'electron';
import { IpcChannel, type FileFilter, type IpcResult, type MessageKind } from '../api/MonocleApi';
import type { RenameEntry } from '../models/RenameEntry';
import type { RenameOptions } from '../models/RenameOptions';
import { ReceiptSourceService } from '../services/ReceiptSourceService';
import { RenameService } from '../services/RenameService';

// IPC arguments arrive untyped, so each handler declares the types it expects.
type Handler = (event: IpcMainInvokeEvent, ...args: any[]) => unknown;

// Handles the channel and returns the handler's result, or its error message, as an IpcResult.
function handle(channel: string, handler: Handler): void {
  ipcMain.handle(channel, async (event, ...args): Promise<IpcResult<unknown>> => {
    try {
      return { value: await handler(event, ...args) };
    } catch (error) {
      return { error: error instanceof Error ? error.message : String(error) };
    }
  });
}

// Returns the window that sent the message, so that a dialog opens modal to it.
function getSenderWindow(event: IpcMainInvokeEvent): BrowserWindow {
  const window = BrowserWindow.fromWebContents(event.sender);

  if (window === null) {
    throw new Error('The message did not come from a window.');
  }

  return window;
}

// Checks that the path points to an existing folder; a path the system cannot parse is no folder.
function directoryExists(path: string): boolean {
  try {
    return statSync(path, { throwIfNoEntry: false })?.isDirectory() ?? false;
  } catch {
    return false;
  }
}

export function registerIpcHandlers(): void {
  handle(IpcChannel.IsSupported, (_event, path: string) => ReceiptSourceService.isSupported(path));

  handle(IpcChannel.GetRenameEntries, (_event, inputPath: string) => RenameService.getRenameEntries(inputPath));

  handle(IpcChannel.Rename, (_event, inputPath: string, options: RenameOptions, entries: RenameEntry[]) =>
    RenameService.rename(inputPath, options, entries, path => shell.trashItem(path))
  );

  handle(IpcChannel.DirectoryExists, (_event, path: string) => directoryExists(path));

  handle(IpcChannel.ChooseInputFile, async (event, title: string, filters: FileFilter[]) => {
    const result = await dialog.showOpenDialog(getSenderWindow(event), { title, filters, properties: ['openFile'] });

    return result.canceled ? null : (result.filePaths[0] ?? null);
  });

  handle(IpcChannel.ChooseOutputFolder, async (event, title: string) => {
    const result = await dialog.showOpenDialog(getSenderWindow(event), { title, properties: ['openDirectory'] });

    return result.canceled ? null : (result.filePaths[0] ?? null);
  });

  handle(IpcChannel.ShowMessage, async (event, kind: MessageKind, title: string, message: string) => {
    await dialog.showMessageBox(getSenderWindow(event), { type: kind, title, message });
  });

  handle(IpcChannel.OpenLink, async (_event, url: string) => {
    // Only web pages go to the browser: openExternal would also start local programs.
    if (new URL(url).protocol === 'https:') {
      await shell.openExternal(url);
    }
  });
}
