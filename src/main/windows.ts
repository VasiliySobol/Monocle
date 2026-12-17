import { join } from 'node:path';
import { app, BrowserWindow } from 'electron';
import type { UiLanguage } from '../models/UiLanguage';

const preloadPath = join(import.meta.dirname, '../preload/preload.cjs');
const iconPath = join(app.getAppPath(), 'resources', 'monocle.ico');

const aboutWidth = 550;

// Loads a page of the views: from the Vite dev server while developing, from the built files otherwise.
function loadView(window: BrowserWindow, page: string, query: Record<string, string> = {}): void {
  const devServerUrl = app.isPackaged ? undefined : process.env.ELECTRON_RENDERER_URL;

  if (devServerUrl === undefined) {
    void window.loadFile(join(import.meta.dirname, `../renderer/${page}.html`), { query });
    return;
  }

  const url = new URL(`${page}.html`, `${devServerUrl}/`);
  url.search = new URLSearchParams(query).toString();
  void window.loadURL(url.href);
}

// Keeps the window on its own pages and, while developing, opens the developer tools on F12.
function prepareWindow(window: BrowserWindow): void {
  window.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));
  window.webContents.on('will-navigate', event => event.preventDefault());

  if (!app.isPackaged) {
    window.webContents.on('before-input-event', (_event, input) => {
      if (input.type === 'keyDown' && input.key === 'F12') {
        window.webContents.toggleDevTools();
      }
    });
  }
}

// Places the window in the middle of its owner.
function centerOver(window: BrowserWindow, owner: BrowserWindow): void {
  const ownerBounds = owner.getBounds();
  const bounds = window.getBounds();

  window.setPosition(
    Math.round(ownerBounds.x + (ownerBounds.width - bounds.width) / 2),
    Math.round(ownerBounds.y + (ownerBounds.height - bounds.height) / 2)
  );
}

export function createMonocleWindow(): BrowserWindow {
  const window = new BrowserWindow({
    width: 690,
    height: 880,
    minWidth: 690,
    minHeight: 880,
    center: true,
    show: false,
    title: 'Monocle',
    icon: iconPath,
    webPreferences: { preload: preloadPath, sandbox: true }
  });

  prepareWindow(window);
  window.once('ready-to-show', () => window.show());
  loadView(window, 'MonocleWindow');

  return window;
}

export function createAboutWindow(owner: BrowserWindow, language: UiLanguage): BrowserWindow {
  const window = new BrowserWindow({
    parent: owner,
    modal: true,
    show: false,
    width: aboutWidth,
    height: 100,
    useContentSize: true,
    resizable: false,
    minimizable: false,
    maximizable: false,
    skipTaskbar: true,
    icon: iconPath,
    webPreferences: { preload: preloadPath, sandbox: true }
  });

  prepareWindow(window);
  // On Windows every window gets the application menu, but a dialog has none.
  window.removeMenu();

  // The window takes the height of its content, which is known only once the page is rendered.
  window.once('ready-to-show', async () => {
    const contentHeight: number = await window.webContents.executeJavaScript('document.body.scrollHeight');
    window.setContentSize(aboutWidth, contentHeight);
    centerOver(window, owner);
    window.show();
  });
  loadView(window, 'AboutWindow', { language });

  return window;
}
