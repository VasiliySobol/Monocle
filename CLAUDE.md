# Monocle

Light and smart converter for Monobank receipt PDFs.

## Stack

- .NET 9, WPF, C#
  - WPF drops `System.IO` from implicit usings: add `using System.IO;` explicitly
- PdfPig — PDF text extraction
- xUnit — tests

## Build and test

- Build: `dotnet build Monocle.sln`
- Test: `dotnet test Monocle.sln`
- One test class: `dotnet test Monocle.sln --filter "FullyQualifiedName~NamingPatternServiceTests"`
- Run: `dotnet run --project Monocle`

## How we work

- If you are unsure about a fact, path, version, or name, state this explicitly and propose a runtime check instead of guessing

## Domain

Monocle renames Monobank receipts for Ukrainian utilities: a ZIP archive or a single PDF goes in, files like `2026.04 Електроенергія.pdf` come out, optionally inside a `2026.04 Квітень` subfolder.

1. Setting `InputPath` calls `RenameService.GetRenameEntries`: `ReceiptSourceService` reads the PDF text, `ServiceRecognitionService` names the service, `ReceiptPeriodService` finds the billing period
2. The ViewModel builds the preview with `NamingPatternService.Apply` and pins the fallback period at that moment
3. `RenameService.Rename` writes exactly the previewed names; the subfolder name comes from `NamingPatternService.GetSubfolderName`

- Service keys and period regexes are matched in order and the first match wins, so more specific ones go first
- A receipt without a period takes the period shared by the others; if there is none, the previous month (the fallback period)
- The source goes to the Recycle Bin only on request, and only if every receipt was renamed and the archive holds no other files
- Receipt texts, service and month names are Ukrainian

## Architecture

Use MVVM pattern:

- `Models/` — data classes
- `ViewModels/` — UI state, `INotifyPropertyChanged`, commands; domain logic lives in `Services/`
- `Commands/` — `ICommand` classes wrapping ViewModel delegates; `CanExecuteChanged` is hooked to `CommandManager.RequerySuggested`, so WPF re-queries `CanExecute` by itself
- `Services/` — static stateless helpers used by ViewModels; every class name ends with `Service`
  - Why static: services hold almost no state, so tests call their methods directly, and an app this simple has no need for DI
- `Views/` — XAML only; code-behind may only hand an event that cannot be bound to a command over to the ViewModel, as `DropZone_Drop` does with `DropInputCommand`
- Bind UI to ViewModels via data binding; avoid code-behind

## Styling

- All colors, styles and data templates live in `Views/Styles.xaml`, merged into every window (`MonocleWindow.xaml`, `AboutWindow.xaml`) via `Window.Resources`
- Components set only `Style="{StaticResource ...}"`; visual properties (colors, fonts, sizes, margins, paddings) go into a named style, not inline
- Left on the element: layout placement (`Grid.Row`, `Grid.Column`, `DockPanel.Dock`), `x:Name`, content, bindings and behavior (`Command`, `AllowDrop`, events)
- Colors are palette brushes (`Ink`, `Muted`, `Accent`, ...) defined at the top of `Styles.xaml`; no hex values in styles or views
- A style may reference only resources declared above it in `Styles.xaml`
- For the same reason the window's style is set in `<Window.Style>` after `Window.Resources`, not as a `Style` attribute on the window
- Styles must not use `ElementName` bindings — bind to ViewModel properties instead

## UI language

- The UI is Ukrainian by default and switches to English at runtime via Налаштування → Мова
- Menus follow Windows conventions: Файл (open, exit), Налаштування (language), Довідка → Про програму; an item that opens a dialog for input ends with "..."
- Every UI text lives in `UiTextService` with the same key in both language dictionaries (`UiTextServiceTests` checks this); never hardcode UI text in XAML or the ViewModel
- XAML binds `{Binding Text[Key]}`; inside the row template the DataContext is a `RenameEntry`, so bind `DataContext.Text[Key]` with `RelativeSource AncestorType=ItemsControl`
- The ViewModel reads `Text["Key"]`; on a language switch `SetLanguage` raises `PropertyChanged` for `Text` and for every computed text property
- Service, month and subfolder names are data for file names, not UI: they stay Ukrainian in any language
- Code, comments and test names stay English
- A count must agree with its noun: use `UiTextService.FormatFileCount` (`1 файл`, `2 файли`, `5 файлів` / `1 file`, `2 files`) or put it after a colon (`Перейменовано файлів: 3 з 5`)
- Pattern tokens stay Latin `YYYY` and `MM`: `NamingPatternService.Sanitize` drops anything else, Cyrillic `РРРР` and `ММ` included

## Tests

- `Monocle.Tests/` mirrors the app folders with one test class per class: `Services/RenameServiceTests.cs`, `ViewModels/MonocleViewModelTests.cs`
- Test names follow `Member_Scenario_Expected`, the scenario is optional: `Apply_NoPeriod_UsesFallbackPeriod`, `Sanitize_KeepsOnlyTokensDigitsAndSeparators`
- Each test is split by `// Arrange`, `// Act`, `// Assert` comments; `// Arrange` is left out when there is nothing to set up
- No binary fixtures: `TestUtilities/TestFiles` generates PDFs and ZIPs at runtime, `TestUtilities/TempDirectory` gives a folder deleted on `Dispose` (such test classes are `sealed` and `IDisposable`)
- Tests never run code that opens a dialog, shows a `MessageBox` or shuts the app down, and never let `RenameService` really delete the source: it would land in the Recycle Bin
## Comments

- Use `//` comments, not `///` XML docs
- Every method in `Services/` gets a one-line comment saying what it does; elsewhere comment only what the code cannot tell, like why an order matters