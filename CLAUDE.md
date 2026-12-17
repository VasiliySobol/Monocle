# Monocle

Light and smart converter for Monobank receipt PDFs.

## Stack

- Electron 45, TypeScript 7 (strict), electron-vite 6 on Vite 8
- pdfjs-dist (pdf.js) — PDF text extraction; JSZip — ZIP archives
- Vitest — tests; happy-dom for page tests; pdfkit generates test PDFs
- electron-builder — Windows packaging

## Build and test

- Install: `npm install`
- Build: `npm run build` (typecheck, then electron-vite build into `out/`)
- Typecheck only: `npm run typecheck` (`tsconfig.node.json` for main, preload, services and tests; `tsconfig.web.json` for the page)
- Test: `npm test`
- One test file: `npx vitest run tests/services/NamingPatternService.test.ts`; one test: add `-t "apply_NoPeriod"`
- Run: `npm run dev` (Vite dev server; F12 opens DevTools); `npm start` runs the built app
- Package: `npm run dist` (NSIS installer into `dist/`); the package leaves out what pdf.js never loads here: `@napi-rs/canvas` (rendering only, ~38 MB), its non-legacy build, viewer, types and source maps
- A shell with `ELECTRON_RUN_AS_NODE=1` (a VS Code extension host passes it on) starts Electron as plain Node, which fails with "bad option": unset it first, e.g. `env -u ELECTRON_RUN_AS_NODE npm run dev`

## How we work

- If you are unsure about a fact, path, version, or name, state this explicitly and propose a runtime check instead of guessing

## Domain

Monocle renames Monobank receipts for Ukrainian utilities: a ZIP archive or a single PDF goes in, files like `2026.04 Електроенергія.pdf` come out, optionally inside a `2026.04 Квітень` subfolder.

1. Setting `inputPath` asks the main process for `RenameService.getRenameEntries`: `ReceiptSourceService` reads the PDF text, `ServiceRecognitionService` names the service, `ReceiptPeriodService` finds the billing period
2. The view model builds the preview with `NamingPatternService.apply` and pins the fallback period at that moment
3. `RenameService.rename` writes exactly the previewed names; the subfolder name comes from `NamingPatternService.getSubfolderName`

- Service keys and period regexes are matched in order and the first match wins, so more specific ones go first
- A receipt without a period takes the period shared by the others; if there is none, the previous month (the fallback period)
- The source goes to the Recycle Bin only on request, and only if every receipt was renamed and the archive holds no other files
- Receipt texts, service and month names are Ukrainian

## Architecture

The page runs sandboxed, without access to files or dialogs; the main process does that work. Use MVVM in the page:

- `src/main/` — Electron main process: windows, the application menu, dialogs and the IPC handlers that call the services
- `src/preload/` — gives the page `window.monocle`, the `MonocleApi` from `src/api/`; each call goes over IPC to the main process
- `src/api/` — the bridge contract and IPC channel names shared by main, preload and page
- `src/models/` — plain data interfaces; they cross IPC, where class methods would be lost
- `src/viewmodels/` — UI state; extend `ObservableObject` and raise `onPropertyChanged`; domain logic lives in `src/services/`; files and dialogs are reached only through the `MonocleApi` passed to the constructor
- `src/commands/` — `Command` classes wrapping view model delegates; the binder re-queries `canExecute` after every property change, so commands need no change event
- `src/services/` — static stateless helpers; every class name ends with `Service`
  - Why static: services hold almost no state, so tests call their methods directly, and an app this simple has no need for DI
  - `ReceiptSourceService` and `RenameService` use Node (fs, pdf.js, JSZip), so only the main process imports them; the other services are pure and also run in the page
- `src/views/` — HTML pages, `Styles.css`, `Binder` and one script per page; the script binds the page and only hands over what cannot be bound, as `MonocleWindow.ts` does with dropped files and menu commands
- Bind pages to view models with `data-*` attributes (`Binder` lists them); keep logic out of page scripts

- Menu items live in the main process and run view model commands by name (`onCommand`); the main process keeps the UI language for the menu and the About window
- A path change starts an asynchronous check; a check that a newer change replaced is dropped (`inputVersion`, `outputVersion`), and tests await `inputLoaded` and `outputChecked`
- The main entry is an ES module but must not `await app.whenReady()` at top level: Electron emits `ready` only after the entry module is evaluated
- The preload script is built as CommonJS (`preload.cjs`), as a sandboxed preload cannot be an ES module

## Styling

- All colors and styles live in `src/views/Styles.css`, linked by every page (`MonocleWindow.html`, `AboutWindow.html`)
- Elements set only `class`; visual properties (colors, fonts, sizes, margins, paddings) go into a class rule, never into a `style` attribute
- Left on the element: structure, `id`, content, `data-*` bindings and behavior attributes (`type`, `for`, `href`)
- Colors are palette variables (`--ink`, `--muted`, `--accent`, ...) defined in `:root` at the top of `Styles.css`; no hex values anywhere else
- A style built on another one is a second class on the element: `class="card section-card"`
- Looks that depend on state stay in CSS: the empty-preview hint shows through `:has(.rename-list:empty)`, so the list element must hold no whitespace

## UI language

- The UI is Ukrainian by default and switches to English at runtime via Налаштування → Мова
- Menus follow Windows conventions: Файл (open, exit), Налаштування (language), Довідка → Про програму; an item that opens a dialog for input ends with "..."; `&` marks the access key
- Every UI text lives in `UiTextService` with the same key in both language dictionaries (the compiler and `UiTextService.test.ts` check this); never hardcode UI text in pages or view models
- Pages bind `data-text="Key"`; inside a list item template `data-text` still reads the view model's texts, and `data-item-text` reads the item
- View models read `this.text.Key`; on a language switch `setLanguage` raises a change of `text` and of every computed text property
- The page tests check that every `data-text`, `data-bind`, `data-items` and `data-command` name in the pages exists
- Service, month and subfolder names are data for file names, not UI: they stay Ukrainian in any language
- Code, comments and test names stay English
- A count must agree with its noun: use `UiTextService.formatFileCount` (`1 файл`, `2 файли`, `5 файлів` / `1 file`, `2 files`) or put it after a colon (`Перейменовано файлів: 3 з 5`)
- Pattern tokens stay Latin `YYYY` and `MM`: `NamingPatternService.sanitize` drops anything else, Cyrillic `РРРР` and `ММ` included

## Tests

- `tests/` mirrors `src/` with one test file per class: `tests/services/RenameService.test.ts`, `tests/viewmodels/MonocleViewModel.test.ts`
- Test names follow `member_Scenario_Expected`, the scenario is optional: `apply_NoPeriod_UsesFallbackPeriod`, `sanitize_KeepsOnlyTokensDigitsAndSeparators`; `it.each` cases put their values in the name
- Each test is split by `// Arrange`, `// Act`, `// Assert` comments; `// Arrange` is left out when there is nothing to set up
- No binary fixtures: `tests/testUtilities/TestFiles` generates PDFs and ZIPs at runtime, `TempDirectory` gives a folder that `afterEach` removes with `dispose()`
- View models get `TestApi` in place of the preload bridge: it runs the services in the test and records messages, links and recycled files, so every command can run
- `RenameService.rename` takes the recycling function as a parameter: the app passes Electron's `shell.trashItem`, tests pass one that deletes the file, so no test reaches the real Recycle Bin
- Page tests start with `// @vitest-environment happy-dom`

## Comments

- Use `//` comments, not `/** */` JSDoc
- Every method in `src/services/` gets a one-line comment saying what it does; elsewhere comment only what the code cannot tell, like why an order matters

## Code style

- Two-space indent, single quotes, semicolons, no trailing commas
- One exported class per file, named like the class: `RenameService.ts`
- Public static constants are PascalCase (`ReceiptSourceService.PdfExtension`); module-private constants are camelCase
