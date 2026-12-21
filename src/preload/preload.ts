import { contextBridge, ipcRenderer, webUtils } from 'electron';
import { IpcChannel, type IpcResult, type MonocleApi } from '../api/MonocleApi';

// Invokes a main process handler and throws its error again with the original message.
async function invoke<T>(channel: string, ...args: unknown[]): Promise<T> {
  const result = (await ipcRenderer.invoke(channel, ...args)) as IpcResult<T>;

  if ('error' in result) {
    throw new Error(result.error);
  }

  return result.value;
}

const api: MonocleApi = {
  isSupported: path => invoke(IpcChannel.IsSupported, path),
  getRenameEntries: inputPath => invoke(IpcChannel.GetRenameEntries, inputPath),
  rename: (inputPath, options, entries) => invoke(IpcChannel.Rename, inputPath, options, entries),
  getServiceRules: () => invoke(IpcChannel.GetServiceRules),
  saveServiceRules: rules => invoke(IpcChannel.SaveServiceRules, rules),
  serviceRulesFileExists: () => invoke(IpcChannel.ServiceRulesFileExists),
  openServiceRulesFile: () => invoke(IpcChannel.OpenServiceRulesFile),
  directoryExists: path => invoke(IpcChannel.DirectoryExists, path),
  chooseInputFile: (title, filters) => invoke(IpcChannel.ChooseInputFile, title, filters),
  chooseOutputFolder: title => invoke(IpcChannel.ChooseOutputFolder, title),
  showMessage: (kind, title, message) => invoke(IpcChannel.ShowMessage, kind, title, message),
  confirm: (title, message, confirmButton, cancelButton) =>
    invoke(IpcChannel.Confirm, title, message, confirmButton, cancelButton),
  openLink: url => invoke(IpcChannel.OpenLink, url),
  closeWindow: () => window.close(),
  // Pages have no file paths since Electron 32, only the preload script can still get one.
  getPathForFile: file => webUtils.getPathForFile(file),
  onCommand: listener => {
    ipcRenderer.on(IpcChannel.Command, (_event, command: string, parameter?: unknown) => listener(command, parameter));
  }
};

contextBridge.exposeInMainWorld('monocle', api);
