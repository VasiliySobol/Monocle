import { existsSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { app, BrowserWindow, dialog, ipcMain, shell, type IpcMainInvokeEvent } from 'electron';
import { IpcChannel, type FileFilter, type IpcResult, type MessageKind } from '../api/MonocleApi';
import type { RenameEntry } from '../models/RenameEntry';
import type { RenameOptions } from '../models/RenameOptions';
import type { ServiceRule } from '../models/ServiceRule';
import { ReceiptSourceService } from '../services/ReceiptSourceService';
import { RenameService } from '../services/RenameService';
import { ServiceRuleFileService } from '../services/ServiceRuleFileService';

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

// onServiceRulesSaved lets the main window recognize its receipts again with the new rules.
export function registerIpcHandlers(onServiceRulesSaved: () => void): void {
  // The file is read anew each time, as the user may edit it by hand while the app runs.
  const serviceRulesPath = join(app.getPath('userData'), 'services.json');
  const readServiceRules = () => ServiceRuleFileService.read(serviceRulesPath);

  handle(IpcChannel.IsSupported, (_event, path: string) => ReceiptSourceService.isSupported(path));

  handle(IpcChannel.GetRenameEntries, (_event, inputPath: string) =>
    RenameService.getRenameEntries(inputPath, readServiceRules)
  );

  handle(IpcChannel.Rename, (_event, inputPath: string, options: RenameOptions, entries: RenameEntry[]) =>
    RenameService.rename(inputPath, options, entries, path => shell.trashItem(path))
  );

  handle(IpcChannel.GetServiceRules, readServiceRules);

  handle(IpcChannel.SaveServiceRules, async (_event, rules: ServiceRule[]) => {
    await ServiceRuleFileService.write(serviceRulesPath, rules);
    onServiceRulesSaved();
  });

  handle(IpcChannel.ServiceRulesFileExists, () => existsSync(serviceRulesPath));

  handle(IpcChannel.OpenServiceRulesFile, async () => {
    await ServiceRuleFileService.createIfMissing(serviceRulesPath);

    // openPath reports a failure as its result instead of throwing.
    const error = await shell.openPath(serviceRulesPath);

    if (error !== '') {
      throw new Error(error);
    }
  });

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

  handle(
    IpcChannel.Confirm,
    async (event, title: string, message: string, confirmButton: string, cancelButton: string) => {
      // Enter and Escape both pick the cancel button, so nothing is lost by a key pressed out of habit.
      // noLink keeps the custom buttons as buttons: Windows would otherwise show them as command links.
      const { response } = await dialog.showMessageBox(getSenderWindow(event), {
        type: 'warning',
        title,
        message,
        buttons: [confirmButton, cancelButton],
        defaultId: 1,
        cancelId: 1,
        noLink: true
      });

      return response === 0;
    }
  );

  handle(IpcChannel.OpenLink, async (_event, url: string) => {
    // Only web pages go to the browser: openExternal would also start local programs.
    if (new URL(url).protocol === 'https:') {
      await shell.openExternal(url);
    }
  });
}
