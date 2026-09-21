# RapidPdfReceiptOrganizer

Light and smart converter for bank receipt PDFs.

## Stack

- .NET 9, WPF, C#

## How we work

- If you are unsure about a fact, path, version, or name, state this explicitly and propose a runtime check instead of guessing

## Architecture

Use MVVM pattern:

- `Models/` — data classes
- `ViewModels/` — business logic, `INotifyPropertyChanged`, commands
- `Views/` — XAML only, no logic in code-behind
- Bind UI to ViewModels via data binding; avoid code-behind