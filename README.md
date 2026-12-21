# Monocle

Light and smart converter for bank receipt PDFs.

Monocle is a Windows desktop app that renames Monobank receipt PDFs for Ukrainian utility payments by billing period and service, producing files like `2026.04 Електроенергія.pdf`.

Files are processed only on your computer and are never sent anywhere.

![Monocle main window with the rename preview](UI_Readme_Screen.jpg)

## Features

- Takes a ZIP archive of receipts or a single PDF: drop it on the window or pick it via **Browse...**
- Recognises the service from the receipt text: electricity, gas, gas delivery, water and sewage, heating and hot water, rent, waste collection. The default list holds only phrases common across Ukraine; local providers are added in the list of services
- The services and the receipt texts that identify them can be changed in **Налаштування → Послуги...** or directly in `%APPDATA%\Monocle\services.json`, which the Electron version shares. **Відновити стандартний список** in that window, or deleting the file, brings back the defaults
- Finds the billing period in the receipt. A receipt without one takes the period shared by the other receipts, otherwise the previous month
- Shows a preview of the new names before anything is written
- Customisable date part of the name: `YYYY` and `MM` are replaced with the year and month (default `YYYY.MM`). A year or month can be written explicitly
- Optionally puts the files in a subfolder like `2026.04 Квітень`
- Optionally sends the input file to the Recycle Bin, but only if every receipt was renamed and the archive holds nothing but PDFs
- Unrecognised receipts are skipped and reported
- Ukrainian interface by default, English via **Налаштування → Мова**

## Requirements

- Windows
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) to build from source

## Build and run

```
dotnet build Monocle.sln
dotnet run --project Monocle
```

Run the tests:

```
dotnet test Monocle.sln
```

## Project structure

- `Monocle/` — the WPF app (MVVM): `Models/`, `ViewModels/`, `Commands/`, `Services/` (domain logic), `Views/`
- `Monocle.Tests/` — xUnit tests mirroring the app folders. Test PDFs and ZIPs are generated in code, not stored as fixtures

## License

Monocle is released under the MIT License, Copyright (c) 2026 Vasyl Sobol. See [LICENSE](LICENSE) for the full text.

## Credits

Built with .NET and WPF using the [PdfPig](https://github.com/UglyToad/PdfPig) library (Apache License 2.0).

Monocle is an independent project, not affiliated with or endorsed by monobank.
