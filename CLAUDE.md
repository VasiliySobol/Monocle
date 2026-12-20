# Monocle

Light and smart converter for Monobank receipt PDFs.

## Stack

- .NET 9, WPF, C# (WPF drops `System.IO` from implicit usings: add `using System.IO;`)
- PdfPig for PDF text, xUnit for tests

## Build and test

- `dotnet build Monocle.sln`, `dotnet test Monocle.sln`, `dotnet run --project Monocle`
- One test class: `dotnet test Monocle.sln --filter "FullyQualifiedName~NamingPatternServiceTests"`

## How we work

- Unsure about a fact, path, version or name? Say so and propose a runtime check instead of guessing

## Domain

A ZIP or a single Monobank receipt PDF for Ukrainian utilities goes in; files like `2026.04 Електроенергія.pdf` come out, optionally in a `2026.04 Квітень` subfolder.

1. Setting `InputPath` calls `RenameService.GetRenameEntries`: `ReceiptSourceService` reads the PDF text, `ServiceRecognitionService` names the service, `ReceiptPeriodService` finds the period
2. The ViewModel builds the preview with `NamingPatternService.Apply` and pins the fallback period then
3. `RenameService.Rename` writes exactly the previewed names; the subfolder name comes from `NamingPatternService.GetSubfolderName`

- Service keys and period regexes: first match wins, so more specific ones go first
- A receipt without a period takes the one shared by the others, else the previous month (the fallback period)
- The source goes to the Recycle Bin only on request, if every receipt was renamed and the archive holds no other files
- Receipt texts, service and month names are Ukrainian

## Architecture (MVVM)

- `Models/` — data classes
- `ViewModels/` — UI state, `INotifyPropertyChanged`, commands; domain logic lives in `Services/`
- `Commands/` — `ICommand` classes wrapping ViewModel delegates; `CanExecuteChanged` hooks `CommandManager.RequerySuggested`, so WPF re-queries `CanExecute` itself
- `Services/` — static stateless helpers, class names end with `Service`; static because they hold almost no state, tests call them directly, and the app needs no DI
- `Views/` — XAML only, bound to ViewModels; code-behind may only pass an unbindable event to the ViewModel, as `DropZone_Drop` does with `DropInputCommand`

## Styling

- Colors, styles and data templates live in `Views/Styles.xaml`, merged into every window via `Window.Resources`
- Elements set only `Style="{StaticResource ...}"`; visual properties (colors, fonts, sizes, margins, paddings) go into named styles
- Left on the element: layout placement (`Grid.Row`, `DockPanel.Dock`, ...), `x:Name`, content, bindings and behavior (`Command`, `AllowDrop`, events)
- Colors are palette brushes (`Ink`, `Muted`, `Accent`, ...) at the top of `Styles.xaml`; no hex values elsewhere
- A style references only resources declared above it, so the window style goes in `<Window.Style>` after `Window.Resources`
- No `ElementName` bindings in styles; bind to ViewModel properties

## UI language

- Ukrainian by default, English at runtime via Налаштування → Мова
- Menus follow Windows conventions: Файл (open, exit), Налаштування (language), Довідка → Про програму; items opening an input dialog end with "..."
- All UI texts live in `UiTextService`, same keys in both languages (`UiTextServiceTests` checks); never hardcode UI text in XAML or the ViewModel
- XAML binds `{Binding Text[Key]}`; in the row template (DataContext is a `RenameEntry`) bind `DataContext.Text[Key]` with `RelativeSource AncestorType=ItemsControl`
- The ViewModel reads `Text["Key"]`; `SetLanguage` raises `PropertyChanged` for `Text` and every computed text property
- Service, month and subfolder names are file-name data, not UI: always Ukrainian
- Code, comments and test names are English
- Counts agree with nouns: `UiTextService.FormatFileCount` (`2 файли`, `5 файлів` / `2 files`) or after a colon (`Перейменовано файлів: 3 з 5`)
- Pattern tokens are Latin `YYYY` and `MM`; `NamingPatternService.Sanitize` drops everything else, Cyrillic `РРРР`/`ММ` included

## Tests

- `Monocle.Tests/` mirrors the app folders, one test class per class: `Services/RenameServiceTests.cs`
- Names: `Member_Scenario_Expected`, scenario optional: `Apply_NoPeriod_UsesFallbackPeriod`
- `// Arrange`, `// Act`, `// Assert` sections; omit `// Arrange` when empty
- No binary fixtures: `TestUtilities/TestFiles` generates PDFs and ZIPs; `TestUtilities/TempDirectory` is deleted on `Dispose` (such classes are `sealed`, `IDisposable`)
- Never run code that opens a dialog, shows a `MessageBox` or shuts the app down, nor let `RenameService` really delete the source (Recycle Bin)

## Comments

- `//` comments, not `///` XML docs
- Every `Services/` method gets a one-line comment on what it does; elsewhere comment only what code cannot tell, like why an order matters
