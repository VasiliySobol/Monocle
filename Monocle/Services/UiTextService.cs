using Monocle.Models;

namespace Monocle.Services;

public static class UiTextService
{
    // Keys are the names the views bind to as Text[Key]; both languages must have the same keys.
    private static readonly Dictionary<string, string> Ukrainian = new()
    {
        ["MenuFile"] = "_Файл",
        ["MenuOpen"] = "_Відкрити ZIP або PDF...",
        ["MenuExit"] = "Ви_хід",
        ["MenuSettings"] = "_Налаштування",
        ["MenuLanguage"] = "_Мова",
        ["MenuHelp"] = "_Довідка",
        ["MenuAbout"] = "_Про програму",

        ["Subtitle"] = "Перейменовує PDF-квитанції Monobank із ZIP-архіву або окремого PDF-файлу за розрахунковим періодом",
        ["InputLabel"] = "ВХІДНИЙ ФАЙЛ (ZIP АБО PDF)",
        ["Browse"] = "Огляд...",
        ["DropTitle"] = "Перетягніть сюди ZIP-архів або PDF-файл",
        ["DropHint"] = "або скористайтеся кнопкою «Огляд...» вище",
        ["OutputLabel"] = "ПАПКА ПРИЗНАЧЕННЯ",
        ["PatternLabel"] = "ШАБЛОН ДАТИ В НАЗВІ ФАЙЛУ",
        ["PatternHint"] = "Частина назви файлу з датою; призначення платежу додається після них автоматично. YYYY і MM (латиницею) замінюються роком і місяцем розрахункового періоду, зазначеного в квитанції. Квитанція без періоду отримує період, спільний для решти квитанцій, а якщо такого немає - попередній місяць. Рік і/або місяць можна вказати явно",
        ["PreviewTitle"] = "Попередній перегляд",
        ["PreviewEmpty"] = "Виберіть вхідний файл, щоб побачити попередній перегляд.",
        ["RowCurrentName"] = "Поточна назва",
        ["RowNewName"] = "Нова назва",
        ["DeleteSource"] = "Видалити вхідний файл (ZIP-архів або PDF) після обробки",
        ["CreateSubfolder"] = "Створити окрему підпапку в папці призначення",
        ["StartRenaming"] = "Почати перейменування",
        ["RenameFiles"] = "Перейменувати {0}",

        ["OpenInputTitle"] = "Виберіть ZIP-архів або PDF-файл",
        ["OpenInputFilter"] = "Підтримувані файли (*.zip;*.pdf)|*.zip;*.pdf|ZIP-архіви (*.zip)|*.zip|PDF-файли (*.pdf)|*.pdf",
        ["OpenOutputTitle"] = "Виберіть папку призначення",

        ["ResultCaption"] = "Результат перейменування",
        ["ResultSummary"] = "Перейменовано файлів: {0} з {1}.\nПапка призначення: {2}",
        ["ResultSkipped"] = "Деякі файли не розпізнано, тому їх пропущено.",
        ["SourceDeleted"] = "Вхідний файл видалено.",
        ["SourceKeptNotAllRenamed"] = "Вхідний файл залишено, бо перейменовано не всі файли.",
        ["SourceKeptOtherFiles"] = "Вхідний файл залишено, бо він містить не лише PDF-файли.",
        ["SourceNotDeleted"] = "Не вдалося видалити вхідний файл.",
        ["RenameFailed"] = "Помилка перейменування:\n{0}",

        ["AboutTitle"] = "Про програму",
        ["AboutVersion"] = "Версія 1.0.0",
        ["AboutDescription"] = "Перейменовує PDF-квитанції monobank за датою та призначенням платежу.\nФайли обробляються лише на цьому комп’ютері й нікуди не надсилаються.",
        ["AboutDisclaimer"] = "Monocle - незалежний проєкт, не пов’язаний з monobank і не схвалений банком.",
        ["AboutCredits"] = "Створено на .NET та WPF із використанням бібліотеки PdfPig (Apache License 2.0).",
        ["Close"] = "Закрити"
    };

    private static readonly Dictionary<string, string> English = new()
    {
        ["MenuFile"] = "_File",
        ["MenuOpen"] = "_Open ZIP or PDF...",
        ["MenuExit"] = "E_xit",
        ["MenuSettings"] = "_Settings",
        ["MenuLanguage"] = "_Language",
        ["MenuHelp"] = "_Help",
        ["MenuAbout"] = "_About",

        ["Subtitle"] = "Renames Monobank receipt PDF files from a ZIP archive or a single PDF file according to the billing period",
        ["InputLabel"] = "INPUT (ZIP OR PDF FILE)",
        ["Browse"] = "Browse...",
        ["DropTitle"] = "Drop a ZIP archive or PDF file here",
        ["DropHint"] = "or use Browse above",
        ["OutputLabel"] = "OUTPUT FOLDER",
        ["PatternLabel"] = "DATE RENAMING PATTERN",
        ["PatternHint"] = "Date part of the file name; the payment purpose is added after it automatically. YYYY and MM are replaced with the year and month of the billing period stated in the receipt. A receipt without a period takes the period shared by the other receipts, otherwise the previous month is used. A year and/or month can be written explicitly",
        ["PreviewTitle"] = "Preview",
        ["PreviewEmpty"] = "Provide an input to see the rename preview.",
        ["RowCurrentName"] = "Original",
        ["RowNewName"] = "Renamed",
        ["DeleteSource"] = "Delete the input file (ZIP archive or PDF) after processing",
        ["CreateSubfolder"] = "Create a separate subfolder inside the output folder",
        ["StartRenaming"] = "Start renaming",
        ["RenameFiles"] = "Rename {0}",

        ["OpenInputTitle"] = "Select ZIP archive or PDF file",
        ["OpenInputFilter"] = "Supported files (*.zip;*.pdf)|*.zip;*.pdf|ZIP archives (*.zip)|*.zip|PDF files (*.pdf)|*.pdf",
        ["OpenOutputTitle"] = "Select output folder",

        ["ResultCaption"] = "Rename result",
        ["ResultSummary"] = "Renamed {0} of {1} file(s).\nOutput folder: {2}",
        ["ResultSkipped"] = "Some files were not recognized and were skipped.",
        ["SourceDeleted"] = "The input file was deleted.",
        ["SourceKeptNotAllRenamed"] = "The input file was kept because not all files were renamed.",
        ["SourceKeptOtherFiles"] = "The input file was kept because it contains files other than PDF.",
        ["SourceNotDeleted"] = "The input file could not be deleted.",
        ["RenameFailed"] = "Rename failed:\n{0}",

        ["AboutTitle"] = "About",
        ["AboutVersion"] = "Version 1.0.0",
        ["AboutDescription"] = "Renames monobank PDF receipts by date and payment purpose.\nFiles are processed only on this computer and are never sent anywhere.",
        ["AboutDisclaimer"] = "Monocle is an independent project, not affiliated with or endorsed by monobank.",
        ["AboutCredits"] = "Built with .NET and WPF using the PdfPig library (Apache License 2.0).",
        ["Close"] = "Close"
    };

    // Returns all UI texts of the language, keyed by the names the views bind to.
    public static IReadOnlyDictionary<string, string> For(UiLanguage language)
    {
        return language == UiLanguage.English ? English : Ukrainian;
    }

    // Formats the count with the noun agreeing with it: "2 файли" in Ukrainian, "2 files" in English.
    public static string FormatFileCount(UiLanguage language, int count)
    {
        var noun = language == UiLanguage.English
            ? count == 1 ? "file" : "files"
            : UkrainianPluralService.GetForm(count, "файл", "файли", "файлів");

        return $"{count} {noun}";
    }
}
