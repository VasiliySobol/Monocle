import { app, Menu, type BrowserWindow } from 'electron';
import { IpcChannel } from '../api/MonocleApi';
import { UiLanguage } from '../models/UiLanguage';
import { UiTextService } from '../services/UiTextService';
import { registerIpcHandlers } from './ipc';
import { createAboutWindow, createMonocleWindow, createServicesWindow } from './windows';

// The menu and the About window are built in this language; the main window's view model follows it.
let language: UiLanguage = UiLanguage.Ukrainian;

// Asks the main window's view model to run its command, as a menu item bound to the command would.
function runCommand(window: BrowserWindow, command: string, parameter?: unknown): void {
  window.webContents.send(IpcChannel.Command, command, parameter);
}

function setLanguage(window: BrowserWindow, newLanguage: UiLanguage): void {
  language = newLanguage;
  Menu.setApplicationMenu(createMenu(window));
  runCommand(window, 'setLanguageCommand', language);
}

// Builds the application menu in the UI language, following Windows conventions.
function createMenu(window: BrowserWindow): Menu {
  const text = UiTextService.for(language);

  return Menu.buildFromTemplate([
    {
      label: text.MenuFile,
      submenu: [
        { label: text.MenuOpen, accelerator: 'CmdOrCtrl+O', click: () => runCommand(window, 'browseInputCommand') },
        { type: 'separator' },
        { label: text.MenuExit, click: () => app.quit() }
      ]
    },
    {
      label: text.MenuSettings,
      submenu: [
        {
          label: text.MenuLanguage,
          // Language names are written in their own language, so they never change
          submenu: [
            {
              label: 'Українська',
              type: 'radio',
              checked: language === UiLanguage.Ukrainian,
              click: () => setLanguage(window, UiLanguage.Ukrainian)
            },
            {
              label: 'English',
              type: 'radio',
              checked: language === UiLanguage.English,
              click: () => setLanguage(window, UiLanguage.English)
            }
          ]
        },
        { label: text.MenuServices, click: () => createServicesWindow(window, language) }
      ]
    },
    {
      label: text.MenuHelp,
      submenu: [{ label: text.MenuAbout, click: () => createAboutWindow(window, language) }]
    }
  ]);
}

app.on('window-all-closed', () => app.quit());

// Not a top-level await: Electron emits ready only after this module is evaluated, so the await would never end.
void app.whenReady().then(() => {
  const monocleWindow = createMonocleWindow();
  // The receipts on show were recognized with the old service rules, so the main window reads them again.
  // The handlers are in place before the page has loaded, as loading only starts the navigation.
  registerIpcHandlers(() => runCommand(monocleWindow, 'reloadInputCommand'));
  Menu.setApplicationMenu(createMenu(monocleWindow));

  // A reloaded page starts in Ukrainian again, so it is told the current language each time it loads.
  monocleWindow.webContents.on('did-finish-load', () => runCommand(monocleWindow, 'setLanguageCommand', language));
});
