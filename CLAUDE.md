# Monocle

## Overview

Monocle is a Windows desktop app (Electron) that renames Monobank receipt PDFs for Ukrainian utilities. The input is a ZIP archive or a single PDF; the app reads each receipt's text, recognises the service (`ServiceRecognitionService`, by rules the user edits in the Services window or in `%APPDATA%\Monocle\services.json`, read by `ServiceRuleFileService`; without the file `ServiceRecognitionService.DefaultRules` apply) and the billing period (`ReceiptPeriodService`), shows a preview of the new names and writes them via `RenameService`, optionally sending the source to the Recycle Bin. Files are processed locally only.

## Tech stack

- Electron 45, electron-vite 6 (Vite 8), TypeScript 7 in strict mode, ES modules
- pdfjs-dist for PDF text, JSZip for archives
- electron-builder for the Windows NSIS installer
- Tests: Vitest 5 with happy-dom; pdfkit generates test PDFs

## Commands

```
npm install
npm run typecheck
npm test
npm run build
```

- `npm run build` runs the typecheck, then `electron-vite build` into `out/`
- `npm run dev` (dev server with hot reload), `npm start` (preview of the built app) and `npm run dist` (installer into `dist/`) exist but were not verified here: the first two open app windows
- The app version lives only in `package.json` (`npm version <x.y.z> --no-git-tag-version`); the About window shows `app.getVersion()`
- `typecheck` checks two projects: `tsconfig.node.json` (main, preload, services, tests) and `tsconfig.web.json` (pages)

## Architecture

MVVM split across Electron processes. `src/main/` (main process) owns files, dialogs and menus and exposes `src/services/` over IPC (`src/main/ipc.ts`); `src/preload/preload.ts` bridges that to the sandboxed pages as `window.monocle`, typed by `src/api/MonocleApi.ts`. Pages in `src/views/` bind to `src/viewmodels/` through `data-*` attributes handled by `src/views/Binder.ts`; commands live in `src/commands/`, data types in `src/models/`. UI texts in both languages live in `src/services/UiTextService.ts`. `tests/` mirrors `src/`.

## Environment Variables

- No secrets or app configuration; the only variable read is `ELECTRON_RENDERER_URL` (`src/main/windows.ts`), set by `electron-vite dev` for unpackaged runs

## Dependency rules (enforced by compiler)

- `src/views/`, `src/viewmodels/` and `src/commands/` are typechecked without Node types (`tsconfig.web.json`), so they cannot use Node APIs or import Node-dependent services (`ReceiptSourceService`, `RenameService`, `ServiceRuleFileService`); they reach those only through `window.monocle`
- View models may import pure services (`NamingPatternService`, `ReceiptPeriodService`, `ServiceRecognitionService`, `UiTextService`)

## Current phase

Version 1.1.0: the core rename flow works and the service rules are user-editable; the work now is polish and maintenance.

## How to work with me

- If you are unsure about a fact, path, version, or name, state this explicitly and propose a runtime check instead of guessing
- Direct technical feedback preferred over diplomatic hedging
- Push back on premature abstractions and over-engineering
- Use str_replace for targeted edits to large markdown files instead of regenerating them
- Don't apologize excessively - acknowledge mistakes briefly and fix them

## Compact Instructions

When compacting, always preserve:
- Current task description and acceptance criteria
- Architecture decisions made in this session
- File paths that were modified
- Test results and their status
