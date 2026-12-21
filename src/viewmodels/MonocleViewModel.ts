import type { FileFilter, MonocleApi } from '../api/MonocleApi';
import { BrowseCommand } from '../commands/BrowseCommand';
import type { Command } from '../commands/Command';
import { DropCommand } from '../commands/DropCommand';
import { LanguageCommand } from '../commands/LanguageCommand';
import { ReloadCommand } from '../commands/ReloadCommand';
import { RenameCommand } from '../commands/RenameCommand';
import type { Period } from '../models/Period';
import type { RenameEntry } from '../models/RenameEntry';
import type { RenameOptions } from '../models/RenameOptions';
import { UiLanguage } from '../models/UiLanguage';
import { NamingPatternService } from '../services/NamingPatternService';
import { ReceiptPeriodService } from '../services/ReceiptPeriodService';
import { UiTextService, type UiTexts } from '../services/UiTextService';
import { ObservableObject } from './ObservableObject';

export class MonocleViewModel extends ObservableObject {
  private _deleteSource = false;
  private _createSubfolder = false;

  private _inputPath = '';
  private _outputPath = '';
  private _namingPattern = 'YYYY.MM';
  private _language: UiLanguage = UiLanguage.Ukrainian;
  private _fallbackPeriod: Period = ReceiptPeriodService.getFallbackPeriod(new Date());
  private _recognizedEntries: RenameEntry[] = [];
  private _previewItems: RenameEntry[] = [];

  // The main process checks the paths asynchronously, so their state is kept until the next check.
  private _isInputSupported = false;
  private _outputFolderExists = false;
  private _isRenaming = false;

  // Each path change counts up, so a check that finishes after a newer one has started is dropped.
  private inputVersion = 0;
  private outputVersion = 0;

  readonly browseInputCommand: Command;
  readonly browseOutputCommand: Command;
  readonly dropInputCommand: Command;
  readonly reloadInputCommand: Command;
  readonly renameCommand: Command;
  readonly setLanguageCommand: Command;

  // Settle when the input set last is read and the output folder set last is checked.
  inputLoaded: Promise<void> = Promise.resolve();
  outputChecked: Promise<void> = Promise.resolve();

  constructor(private readonly api: MonocleApi) {
    super();

    this.browseInputCommand = new BrowseCommand(() => this.browseInput());
    this.browseOutputCommand = new BrowseCommand(() => this.browseOutput());
    this.dropInputCommand = new DropCommand(path => this.setInputPath(path));
    this.reloadInputCommand = new ReloadCommand(() => this.reloadInput());
    this.renameCommand = new RenameCommand(
      () => this.rename(),
      () => this.canRename()
    );
    this.setLanguageCommand = new LanguageCommand(language => this.setLanguage(language));
  }

  // The views bind to text[Key], so a change of text re-reads every label at once.
  get text(): UiTexts {
    return UiTextService.for(this._language);
  }

  get language(): UiLanguage {
    return this._language;
  }

  get inputPath(): string {
    return this._inputPath;
  }

  set inputPath(value: string) {
    this._inputPath = value;
    this.onPropertyChanged('inputPath');
    this.inputLoaded = this.loadInput(value);
  }

  get previewItems(): RenameEntry[] {
    return this._previewItems;
  }

  get previewCountText(): string {
    return this.formatFileCount(this._previewItems.length);
  }

  // Only recognized receipts get a new name, so only they are counted.
  get renameButtonText(): string {
    if (!this._isInputSupported) {
      return this.text.StartRenaming;
    }

    const count = this._previewItems.filter(entry => entry.newName.trim() !== '').length;

    return UiTextService.format(this.text.RenameFiles, this.formatFileCount(count));
  }

  get namingPattern(): string {
    return this._namingPattern;
  }

  set namingPattern(value: string) {
    this._namingPattern = NamingPatternService.sanitize(value);
    this.onPropertyChanged('namingPattern');
    this.updatePreview();
  }

  get outputPath(): string {
    return this._outputPath;
  }

  set outputPath(value: string) {
    this._outputPath = value;
    this.onPropertyChanged('outputPath');
    this.outputChecked = this.checkOutput(value);
  }

  get outputFolderExists(): boolean {
    return this._outputFolderExists;
  }

  get deleteSource(): boolean {
    return this._deleteSource;
  }

  set deleteSource(value: boolean) {
    this._deleteSource = value;
    this.onPropertyChanged('deleteSource');
  }

  get createSubfolder(): boolean {
    return this._createSubfolder;
  }

  set createSubfolder(value: boolean) {
    this._createSubfolder = value;
    this.onPropertyChanged('createSubfolder');
  }

  get isRenaming(): boolean {
    return this._isRenaming;
  }

  private async setInputPath(path: string): Promise<void> {
    this.inputPath = path;
    await this.inputLoaded;
  }

  // Until the main process has read the input, the old preview must not be renamed under the new path.
  private async loadInput(path: string): Promise<void> {
    const version = ++this.inputVersion;
    this._isInputSupported = false;
    this._recognizedEntries = [];
    this.updatePreview();

    try {
      const [isSupported, entries] = await Promise.all([this.api.isSupported(path), this.api.getRenameEntries(path)]);

      if (version !== this.inputVersion) {
        return;
      }

      this._isInputSupported = isSupported;
      this._recognizedEntries = entries;
      this.updatePreview();
    } catch (error) {
      // An unreadable receipt only stays unrecognized, so what fails here is the service rules file the user edited.
      if (version === this.inputVersion) {
        const reason = error instanceof Error ? error.message : String(error);
        await this.api.showMessage('error', this.text.ServicesTitle, UiTextService.format(this.text.ServicesReadFailed, reason));
      }
    }
  }

  // Recognizes the receipts of the current input again, as after the service rules have changed.
  private async reloadInput(): Promise<void> {
    this.inputLoaded = this.loadInput(this._inputPath);
    await this.inputLoaded;
  }

  // Until the folder is found, renaming is off, so a half-typed path is never created by mistake.
  private async checkOutput(path: string): Promise<void> {
    const version = ++this.outputVersion;
    this.setOutputFolderExists(false);

    const exists = await this.api.directoryExists(path);

    if (version === this.outputVersion) {
      this.setOutputFolderExists(exists);
    }
  }

  private setOutputFolderExists(value: boolean): void {
    if (this._outputFolderExists !== value) {
      this._outputFolderExists = value;
      this.onPropertyChanged('outputFolderExists');
    }
  }

  private async browseInput(): Promise<void> {
    const filters: FileFilter[] = [
      { name: this.text.OpenInputFilterSupported, extensions: ['zip', 'pdf'] },
      { name: this.text.OpenInputFilterZip, extensions: ['zip'] },
      { name: this.text.OpenInputFilterPdf, extensions: ['pdf'] }
    ];
    const path = await this.api.chooseInputFile(this.text.OpenInputTitle, filters);

    if (path !== null) {
      await this.setInputPath(path);
    }
  }

  private async browseOutput(): Promise<void> {
    const path = await this.api.chooseOutputFolder(this.text.OpenOutputTitle);

    if (path !== null) {
      this.outputPath = path;
      await this.outputChecked;
    }
  }

  // The fallback period is fixed together with the preview, so renaming gives exactly the names shown.
  private updatePreview(): void {
    this._fallbackPeriod = ReceiptPeriodService.getFallbackPeriod(new Date());

    this._previewItems = this._recognizedEntries.map(entry => ({
      oldName: entry.oldName,
      newName:
        entry.newName === ''
          ? ''
          : NamingPatternService.apply(this._namingPattern, entry.newName, entry.period, this._fallbackPeriod),
      period: entry.period
    }));
    this.onPropertyChanged('previewItems');
    this.onPropertyChanged('previewCountText');
    this.onPropertyChanged('renameButtonText');
  }

  private formatFileCount(count: number): string {
    return UiTextService.formatFileCount(this._language, count);
  }

  private setLanguage(language: UiLanguage): void {
    this._language = language;
    this.onPropertyChanged('text');
    this.onPropertyChanged('language');
    this.onPropertyChanged('previewCountText');
    this.onPropertyChanged('renameButtonText');
  }

  private async rename(): Promise<void> {
    this.setIsRenaming(true);

    try {
      const options: RenameOptions = {
        outputPath: this._outputPath,
        deleteSource: this._deleteSource,
        createSubfolder: this._createSubfolder,
        namingPattern: this._namingPattern,
        fallbackPeriod: this._fallbackPeriod
      };
      const result = await this.api.rename(this._inputPath, options, this._previewItems);

      // A recycled source is gone, so it cannot be renamed again.
      if (result.sourceDeleted) {
        this._isInputSupported = false;
        this.onPropertyChanged('renameButtonText');
      }

      let message = UiTextService.format(
        this.text.ResultSummary,
        result.renamedCount,
        result.totalCount,
        result.targetDirectory
      );

      if (result.renamedCount < result.totalCount) {
        message += '\n' + this.text.ResultSkipped;
      }

      if (this._deleteSource) {
        if (result.sourceDeleted) {
          message += '\n' + this.text.SourceDeleted;
        } else if (result.renamedCount < result.totalCount) {
          message += '\n' + this.text.SourceKeptNotAllRenamed;
        } else if (result.sourceHasOtherFiles) {
          message += '\n' + this.text.SourceKeptOtherFiles;
        } else {
          message += '\n' + this.text.SourceNotDeleted;
        }
      }

      const kind = result.renamedCount === result.totalCount ? 'info' : 'warning';
      await this.api.showMessage(kind, this.text.ResultCaption, message);
    } catch (error) {
      const reason = error instanceof Error ? error.message : String(error);
      await this.api.showMessage('error', this.text.ResultCaption, UiTextService.format(this.text.RenameFailed, reason));
    } finally {
      this.setIsRenaming(false);
    }
  }

  // A second click while the files are being written would write them twice.
  private setIsRenaming(value: boolean): void {
    this._isRenaming = value;
    this.onPropertyChanged('isRenaming');
  }

  private canRename(): boolean {
    return this._isInputSupported && this._outputFolderExists && !this._isRenaming;
  }
}
