import { UiLanguage } from '../models/UiLanguage';
import { UkrainianPluralService } from './UkrainianPluralService';

// Keys are the names the views bind to as data-text="Key"; both languages must have the same keys.
// In menu texts '&' marks the access key, as Electron menus expect.
const ukrainian = {
  MenuFile: '&Файл',
  MenuOpen: '&Відкрити ZIP або PDF...',
  MenuExit: 'Ви&хід',
  MenuSettings: '&Налаштування',
  MenuLanguage: '&Мова',
  MenuServices: '&Послуги...',
  MenuHelp: '&Довідка',
  MenuAbout: '&Про програму',

  Subtitle: 'Перейменовує PDF-квитанції Monobank із ZIP-архіву або окремого PDF-файлу за розрахунковим періодом',
  InputLabel: 'ВХІДНИЙ ФАЙЛ (ZIP АБО PDF)',
  Browse: 'Огляд...',
  DropTitle: 'Перетягніть сюди ZIP-архів або PDF-файл',
  DropHint: 'або скористайтеся кнопкою «Огляд...» вище',
  OutputLabel: 'ПАПКА ПРИЗНАЧЕННЯ',
  PatternLabel: 'ШАБЛОН ДАТИ В НАЗВІ ФАЙЛУ',
  PatternHint:
    'Частина назви файлу з датою; призначення платежу додається після них автоматично. YYYY і MM (латиницею) замінюються роком і місяцем розрахункового періоду, зазначеного в квитанції. Квитанція без періоду отримує період, спільний для решти квитанцій, а якщо такого немає - попередній місяць. Рік і/або місяць можна вказати явно',
  PreviewTitle: 'Попередній перегляд',
  PreviewEmpty: 'Виберіть вхідний файл, щоб побачити попередній перегляд.',
  RowCurrentName: 'Поточна назва',
  RowNewName: 'Нова назва',
  DeleteSource: 'Видалити вхідний файл (ZIP-архів або PDF) після обробки',
  CreateSubfolder: 'Створити окрему підпапку в папці призначення',
  StartRenaming: 'Почати перейменування',
  RenameFiles: 'Перейменувати {0}',

  OpenInputTitle: 'Виберіть ZIP-архів або PDF-файл',
  OpenInputFilterSupported: 'Підтримувані файли (*.zip;*.pdf)',
  OpenInputFilterZip: 'ZIP-архіви (*.zip)',
  OpenInputFilterPdf: 'PDF-файли (*.pdf)',
  OpenOutputTitle: 'Виберіть папку призначення',

  ResultCaption: 'Результат перейменування',
  ResultSummary: 'Перейменовано файлів: {0} з {1}.\nПапка призначення: {2}',
  ResultSkipped: 'Деякі файли не розпізнано, тому їх пропущено.',
  SourceDeleted: 'Вхідний файл видалено.',
  SourceKeptNotAllRenamed: 'Вхідний файл залишено, бо перейменовано не всі файли.',
  SourceKeptOtherFiles: 'Вхідний файл залишено, бо він містить не лише PDF-файли.',
  SourceNotDeleted: 'Не вдалося видалити вхідний файл.',
  RenameFailed: 'Помилка перейменування:\n{0}',

  ServicesTitle: 'Послуги',
  ServicesHint:
    'Квитанція отримує назву першої послуги в списку, ключове слово якої трапляється в її тексті\nПри пошуку ключових слів регістр літер і пробіли не мають значення: "Нафтогаз України" знайдеться і в "НАФТОГАЗУКРАЇНИ"\nКлючові слова розділяються крапкою з комою\nСтандартний список не містить місцевих постачальників (водоканал, ОСББ тощо), їх потрібно додати самостійно',
  ServiceNameLabel: 'НАЗВА ПОСЛУГИ',
  ServiceKeysLabel: 'КЛЮЧОВІ СЛОВА',
  AddService: '+ Додати послугу',
  RestoreDefaultServices: 'Відновити стандартний список',
  OpenServicesFile: 'Відкрити файл JSON',
  CreateServicesFile: 'Створити файл JSON',
  ServicesIncomplete: 'Кожна послуга повинна мати назву та хоча б одне ключове слово.',
  ServicesReadFailed: 'Не вдалося прочитати список послуг:\n{0}',
  ServicesSaveFailed: 'Не вдалося зберегти список послуг:\n{0}',
  ServicesOpenFailed: 'Не вдалося відкрити файл зі списком послуг:\n{0}',
  DiscardChangesQuestion: 'Зміни в списку послуг не збережено. Закрити вікно без збереження?',
  GoBack: 'Повернутися',
  Save: 'Зберегти',
  Cancel: 'Скасувати',

  AboutTitle: 'Про програму',
  AboutVersion: 'Версія {0}',
  AboutDescription:
    'Перейменовує PDF-квитанції monobank за датою та призначенням платежу.\nФайли обробляються лише на цьому комп’ютері й нікуди не надсилаються.',
  AboutDisclaimer: 'Monocle - незалежний проєкт, не пов’язаний з monobank і не схвалений банком.',
  AboutCredits: 'Створено на Electron із використанням бібліотек pdf.js (Apache License 2.0) та JSZip (MIT License).',
  Close: 'Закрити'
};

export type UiTextKey = keyof typeof ukrainian;

// The UI texts of one language, keyed by the names the views bind to.
export type UiTexts = Readonly<Record<UiTextKey, string>>;

// Typed as UiTexts, so the compiler reports a key that English misses or adds.
const english: UiTexts = {
  MenuFile: '&File',
  MenuOpen: '&Open ZIP or PDF...',
  MenuExit: 'E&xit',
  MenuSettings: '&Settings',
  MenuLanguage: '&Language',
  MenuServices: '&Services...',
  MenuHelp: '&Help',
  MenuAbout: '&About',

  Subtitle: 'Renames Monobank receipt PDF files from a ZIP archive or a single PDF file according to the billing period',
  InputLabel: 'INPUT (ZIP OR PDF FILE)',
  Browse: 'Browse...',
  DropTitle: 'Drop a ZIP archive or PDF file here',
  DropHint: 'or use Browse above',
  OutputLabel: 'OUTPUT FOLDER',
  PatternLabel: 'DATE RENAMING PATTERN',
  PatternHint:
    'Date part of the file name; the payment purpose is added after it automatically. YYYY and MM are replaced with the year and month of the billing period stated in the receipt. A receipt without a period takes the period shared by the other receipts, otherwise the previous month is used. A year and/or month can be written explicitly',
  PreviewTitle: 'Preview',
  PreviewEmpty: 'Provide an input to see the rename preview.',
  RowCurrentName: 'Original',
  RowNewName: 'Renamed',
  DeleteSource: 'Delete the input file (ZIP archive or PDF) after processing',
  CreateSubfolder: 'Create a separate subfolder inside the output folder',
  StartRenaming: 'Start renaming',
  RenameFiles: 'Rename {0}',

  OpenInputTitle: 'Select ZIP archive or PDF file',
  OpenInputFilterSupported: 'Supported files (*.zip;*.pdf)',
  OpenInputFilterZip: 'ZIP archives (*.zip)',
  OpenInputFilterPdf: 'PDF files (*.pdf)',
  OpenOutputTitle: 'Select output folder',

  ResultCaption: 'Rename result',
  ResultSummary: 'Renamed {0} of {1} file(s).\nOutput folder: {2}',
  ResultSkipped: 'Some files were not recognized and were skipped.',
  SourceDeleted: 'The input file was deleted.',
  SourceKeptNotAllRenamed: 'The input file was kept because not all files were renamed.',
  SourceKeptOtherFiles: 'The input file was kept because it contains files other than PDF.',
  SourceNotDeleted: 'The input file could not be deleted.',
  RenameFailed: 'Rename failed:\n{0}',

  ServicesTitle: 'Services',
  ServicesHint:
    'A receipt is named after the first service in the list whose keyword occurs in its text\nWhen searching for keywords, letter case and spaces do not matter: "Нафтогаз України" also matches "НАФТОГАЗУКРАЇНИ"\nSeparate keywords with semicolons\nThe default list has no local providers (water utility, homeowners\' association, etc.), add them yourself',
  ServiceNameLabel: 'SERVICE NAME',
  ServiceKeysLabel: 'KEYWORDS',
  AddService: '+ Add service',
  RestoreDefaultServices: 'Restore defaults',
  OpenServicesFile: 'Open JSON file',
  CreateServicesFile: 'Create JSON file',
  ServicesIncomplete: 'Every service needs a name and at least one keyword.',
  ServicesReadFailed: 'Could not read the service list:\n{0}',
  ServicesSaveFailed: 'Could not save the service list:\n{0}',
  ServicesOpenFailed: 'Could not open the service list file:\n{0}',
  DiscardChangesQuestion: 'The changes to the service list are not saved. Close the window without saving?',
  GoBack: 'Go back',
  Save: 'Save',
  Cancel: 'Cancel',

  AboutTitle: 'About',
  AboutVersion: 'Version {0}',
  AboutDescription:
    'Renames monobank PDF receipts by date and payment purpose.\nFiles are processed only on this computer and are never sent anywhere.',
  AboutDisclaimer: 'Monocle is an independent project, not affiliated with or endorsed by monobank.',
  AboutCredits: 'Built with Electron using the pdf.js (Apache License 2.0) and JSZip (MIT License) libraries.',
  Close: 'Close'
};

export class UiTextService {
  // Returns all UI texts of the language, keyed by the names the views bind to.
  static for(language: UiLanguage): UiTexts {
    return language === UiLanguage.English ? english : ukrainian;
  }

  // Formats the count with the noun agreeing with it: "2 файли" in Ukrainian, "2 files" in English.
  static formatFileCount(language: UiLanguage, count: number): string {
    const noun =
      language === UiLanguage.English
        ? count === 1
          ? 'file'
          : 'files'
        : UkrainianPluralService.getForm(count, 'файл', 'файли', 'файлів');

    return `${count} ${noun}`;
  }

  // Replaces the {0}, {1}, ... placeholders in the text with the arguments.
  static format(text: string, ...args: ReadonlyArray<string | number>): string {
    return text.replace(/\{(\d+)\}/g, (placeholder, index: string) =>
      Number(index) < args.length ? String(args[Number(index)]) : placeholder
    );
  }
}
