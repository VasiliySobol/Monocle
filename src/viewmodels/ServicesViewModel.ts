import type { MonocleApi } from '../api/MonocleApi';
import { AddCommand } from '../commands/AddCommand';
import { CloseCommand } from '../commands/CloseCommand';
import type { Command } from '../commands/Command';
import { MoveCommand } from '../commands/MoveCommand';
import { OpenFileCommand } from '../commands/OpenFileCommand';
import { RemoveCommand } from '../commands/RemoveCommand';
import { RestoreCommand } from '../commands/RestoreCommand';
import { SaveCommand } from '../commands/SaveCommand';
import type { ServiceRule } from '../models/ServiceRule';
import type { UiLanguage } from '../models/UiLanguage';
import { ServiceRecognitionService } from '../services/ServiceRecognitionService';
import { UiTextService, type UiTexts } from '../services/UiTextService';
import { ObservableObject } from './ObservableObject';

// Keys are typed on one line; unlike a comma, a semicolon does not occur in the names on receipts.
const keySeparator = ';';

// A service rule as the window edits it, with its keys on one line. The view writes into it as the user types,
// and each change is reported: whether the list differs from the loaded and the default one depends on it.
export class ServiceRuleRow {
  constructor(
    private _name: string,
    private _keys: string,
    private readonly onChanged: () => void
  ) {}

  get name(): string {
    return this._name;
  }

  set name(value: string) {
    this._name = value;
    this.onChanged();
  }

  get keys(): string {
    return this._keys;
  }

  set keys(value: string) {
    this._keys = value;
    this.onChanged();
  }
}

// The Services window is a page of its own, so it gets the UI language from the main process when it opens.
export class ServicesViewModel extends ObservableObject {
  private _rules: ServiceRuleRow[] = [];
  // Until the rules are read, saving would replace them with an empty list.
  private _isLoaded = false;
  // A file that cannot be read is left as it is, unless the user replaces it with the default rules.
  private _isUnreadable = false;
  // Null until checked. Without a file the default rules apply, and openFileCommand creates it.
  private _fileExists: boolean | null = null;
  // The loaded list as it would be saved, in JSON. Null while nothing has been read, as from a broken file:
  // then any list counts as a change, so the defaults restored over that file can be saved.
  private _loadedRulesJson: string | null = null;
  // Set once the user agrees to lose the unsaved changes, so that the window then closes without asking again.
  private _isDiscardConfirmed = false;

  readonly addRuleCommand: Command;
  readonly removeRuleCommand: Command;
  readonly moveRuleUpCommand: Command;
  readonly moveRuleDownCommand: Command;
  readonly restoreDefaultsCommand: Command;
  readonly saveCommand: Command;
  readonly openFileCommand: Command;
  readonly closeCommand: Command;

  constructor(
    private readonly api: MonocleApi,
    private readonly language: UiLanguage
  ) {
    super();

    this.addRuleCommand = new AddCommand(
      () => this.addRule(),
      () => this._isLoaded
    );
    this.removeRuleCommand = new RemoveCommand(rule => this.removeRule(rule));
    this.moveRuleUpCommand = new MoveCommand(
      rule => this.moveRule(rule, -1),
      rule => this.canMoveRule(rule, -1)
    );
    this.moveRuleDownCommand = new MoveCommand(
      rule => this.moveRule(rule, 1),
      rule => this.canMoveRule(rule, 1)
    );
    this.restoreDefaultsCommand = new RestoreCommand(
      () => this.restoreDefaults(),
      () => this.canRestoreDefaults
    );
    this.saveCommand = new SaveCommand(
      () => this.save(),
      () => this.hasChanges
    );
    this.openFileCommand = new OpenFileCommand(() => this.openFile());
    this.closeCommand = new CloseCommand(() => this.close());
  }

  get text(): UiTexts {
    return UiTextService.for(this.language);
  }

  get rules(): ServiceRuleRow[] {
    return this._rules;
  }

  // Says whether openFileCommand opens the file or creates it first; empty until that is known.
  get openFileText(): string {
    if (this._fileExists === null) {
      return '';
    }

    return this._fileExists ? this.text.OpenServicesFile : this.text.CreateServicesFile;
  }

  // True when the list would be saved different from the loaded one.
  get hasChanges(): boolean {
    return this._isLoaded && ServicesViewModel.toJson(this._rules) !== this._loadedRulesJson;
  }

  // Whether the window may close without asking. The view stops the title bar's close button while it may not.
  get canClose(): boolean {
    return !this.hasChanges || this._isDiscardConfirmed;
  }

  // True when the list would be saved different from the default one, or when the file cannot be read at all.
  get canRestoreDefaults(): boolean {
    return this._isUnreadable || (this._isLoaded && !this.isDefaultList());
  }

  // Reads the rules to edit and adds a blank row for a new service, as adding a local provider is what the window
  // is mostly opened for; a blank row is not saved, so it is no change. A broken file is reported and left as it is,
  // to be fixed through openFileCommand or replaced through restoreDefaultsCommand.
  async load(): Promise<void> {
    // Checked apart from reading: a broken file still exists, and opening it is the way to fix it.
    this._fileExists = await this.api.serviceRulesFileExists();
    this.onPropertyChanged('openFileText');

    try {
      const rows = this.toRows(await this.api.getServiceRules());
      // Set before the change is reported, as the binder then asks at once whether saving is possible.
      this._isLoaded = true;
      this._loadedRulesJson = ServicesViewModel.toJson(rows);
      this.setRules([...rows, this.createRow('', '')]);
    } catch (error) {
      this._isUnreadable = true;
      this.onPropertyChanged('canRestoreDefaults');
      await this.showError(this.text.ServicesReadFailed, error);
    }
  }

  private addRule(): void {
    this.setRules([...this._rules, this.createRow('', '')]);
  }

  private removeRule(rule: unknown): void {
    this.setRules(this._rules.filter(item => item !== rule));
  }

  // The first matching rule wins, so the user sets the order.
  private moveRule(rule: unknown, offset: number): void {
    if (!this.canMoveRule(rule, offset)) {
      return;
    }

    const rules = [...this._rules];
    const index = rules.findIndex(item => item === rule);
    [rules[index], rules[index + offset]] = [rules[index + offset], rules[index]];
    this.setRules(rules);
  }

  private canMoveRule(rule: unknown, offset: number): boolean {
    const index = this._rules.findIndex(item => item === rule);

    return index !== -1 && index + offset >= 0 && index + offset < this._rules.length;
  }

  // Only the list in the window changes; the file keeps the old rules until the user saves.
  private restoreDefaults(): void {
    this._isLoaded = true;
    this._isUnreadable = false;
    this.setRules(this.toRows(ServiceRecognitionService.DefaultRules));
  }

  // Rows left blank are dropped; any other row needs a name and a key, otherwise nothing is saved and the window stays.
  private async save(): Promise<void> {
    const rules = ServicesViewModel.toRules(this._rules);

    if (rules.some(rule => rule.name === '' || rule.keys.length === 0)) {
      await this.api.showMessage('warning', this.text.ServicesTitle, this.text.ServicesIncomplete);
      return;
    }

    try {
      await this.api.saveServiceRules(rules);
      // The saved list is the one to compare with now, so the window closes without asking.
      this._loadedRulesJson = ServicesViewModel.toJson(this._rules);
      this.onPropertyChanged('hasChanges');
      this.api.closeWindow();
    } catch (error) {
      await this.showError(this.text.ServicesSaveFailed, error);
    }
  }

  // The file is then edited outside, so the window closes: saving it afterwards would undo those edits.
  private async openFile(): Promise<void> {
    if (!(await this.confirmDiscard())) {
      return;
    }

    try {
      await this.api.openServiceRulesFile();
      this.api.closeWindow();
    } catch (error) {
      await this.showError(this.text.ServicesOpenFailed, error);
    }
  }

  private async close(): Promise<void> {
    if (await this.confirmDiscard()) {
      this.api.closeWindow();
    }
  }

  // Asks before unsaved changes are lost; true when there are none or the user agrees to lose them.
  // The buttons are verbs that answer the question: "Cancel" would mean the opposite of the window's own Cancel.
  private async confirmDiscard(): Promise<boolean> {
    if (!this.canClose) {
      this._isDiscardConfirmed = await this.api.confirm(
        this.text.ServicesTitle,
        this.text.DiscardChangesQuestion,
        this.text.Close,
        this.text.GoBack
      );
    }

    return this.canClose;
  }

  private setRules(rules: ServiceRuleRow[]): void {
    this._rules = rules;
    this.onPropertyChanged('rules');
    this.onRulesEdited();
  }

  // Typing into a row does not change the list itself, only what it would be saved as.
  private onRulesEdited(): void {
    this.onPropertyChanged('hasChanges');
    this.onPropertyChanged('canRestoreDefaults');
  }

  private createRow(name: string, keys: string): ServiceRuleRow {
    return new ServiceRuleRow(name, keys, () => this.onRulesEdited());
  }

  private toRows(rules: readonly ServiceRule[]): ServiceRuleRow[] {
    return rules.map(rule => this.createRow(rule.name, rule.keys.join(keySeparator + ' ')));
  }

  private isDefaultList(): boolean {
    return ServicesViewModel.toJson(this._rules) === JSON.stringify(ServiceRecognitionService.DefaultRules);
  }

  // The rules as they would be saved: names trimmed, keys split, rows left blank dropped.
  private static toRules(rows: readonly ServiceRuleRow[]): ServiceRule[] {
    return rows
      .map(row => ({ name: row.name.trim(), keys: ServicesViewModel.splitKeys(row.keys) }))
      .filter(rule => rule.name !== '' || rule.keys.length > 0);
  }

  // Lists are compared as they would be saved, so spaces around a separator or a blank row are no change.
  // The rules are built as { name, keys }, like the default ones, so their JSON is equal exactly when the rules are.
  private static toJson(rows: readonly ServiceRuleRow[]): string {
    return JSON.stringify(ServicesViewModel.toRules(rows));
  }

  private async showError(text: string, error: unknown): Promise<void> {
    const reason = error instanceof Error ? error.message : String(error);
    await this.api.showMessage('error', this.text.ServicesTitle, UiTextService.format(text, reason));
  }

  private static splitKeys(keys: string): string[] {
    return keys
      .split(keySeparator)
      .map(key => key.trim())
      .filter(key => key !== '');
  }
}
