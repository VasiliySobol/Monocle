# Monocle

## Overview

Monocle is a Windows desktop app that renames Monobank receipt PDFs for Ukrainian utilities. The input is a ZIP archive or a single PDF; the app reads each receipt's text, recognises the service (`ServiceRecognitionService`) and the billing period (`ReceiptPeriodService`), shows a preview of the new names and writes them via `RenameService`, optionally sending the source to the Recycle Bin. Files are processed locally only.

## Tech stack

- .NET 9 (`net9.0-windows`), WPF, C# with nullable and implicit usings enabled
- PdfPig 0.1.15 for PDF text extraction
- Tests: xUnit 2.9.2, Microsoft.NET.Test.Sdk, coverlet.collector

## Commands

```
dotnet build Monocle.sln
dotnet test Monocle.sln
dotnet test Monocle.sln --filter "FullyQualifiedName~NamingPatternServiceTests"
```

- The solution is at the repo root; there is no `Directory.Build.props` or `global.json`

## Architecture

Single WPF project following MVVM: `Monocle/Models/` (data), `Monocle/ViewModels/` (UI state and commands), `Monocle/Commands/` (`ICommand` wrappers), `Monocle/Services/` (static stateless domain helpers, names end with `Service`), `Monocle/Views/` (XAML; shared styles in `Monocle/Views/Styles.xaml`). UI texts in both languages live in `Monocle/Services/UiTextService.cs`. `Monocle.Tests/` mirrors the app folders.

## Dependency rules (enforced by compiler)

- `Monocle.Tests` references `Monocle`; `Monocle` references no other project

## Current phase

Maintenance and polish: the core rename flow works.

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
