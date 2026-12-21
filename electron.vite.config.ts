import { resolve } from 'node:path';
import { defineConfig } from 'electron-vite';

export default defineConfig({
  main: {
    build: {
      rolldownOptions: {
        input: { main: resolve('src/main/main.ts') }
      }
    }
  },
  preload: {
    build: {
      rolldownOptions: {
        input: { preload: resolve('src/preload/preload.ts') },
        // A sandboxed preload script cannot be an ES module, whatever "type" package.json declares
        output: { format: 'cjs', entryFileNames: '[name].cjs' }
      }
    }
  },
  renderer: {
    root: 'src/views',
    build: {
      rolldownOptions: {
        input: {
          MonocleWindow: resolve('src/views/MonocleWindow.html'),
          AboutWindow: resolve('src/views/AboutWindow.html'),
          ServicesWindow: resolve('src/views/ServicesWindow.html')
        }
      }
    }
  }
});
