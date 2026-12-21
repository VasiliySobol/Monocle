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

// Keys share one line; unlike a comma, a semicolon does not occur in receipt names.
const keySeparator = ';';

// Built once: the list is compared with it at every key typed.
const defaultRulesJson = JSON.stringify(ServiceRecognitionService.DefaultRules);

// Loading: nothing to edit yet; saving would replace the rules with an empty list.
// Editing: the list can be changed and saved.
// Unreadable: the file is kept as is, unless the user restores the default rules.
type EditState = 'loading' | 'editing' | 'unreadable';

// A rule as the window edits it, keys on one line. Its setters report each typed change,
// as hasChanges and canRestoreDefaults depend on it.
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
  private _editState: EditState = 'loading';
  // Null until checked; without a file the defaults apply and openFileCommand creates it.
  private _fileExists: boolean | null = null;
  // The rules as last read or saved, in JSON. Null after a failed read: then any list is a change,
  // so the defaults restored over a broken file can be saved.
  private _savedRulesJson: string | null = null;
  // Set once the user agrees to lose the changes, so closing does not ask again.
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
      () => this._editState === 'editing'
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

  // Whether openFileCommand opens or creates the file; empty until known.
  get openFileText(): string {
    if (this._fileExists === null) {
      return '';
    }

    return this._fileExists ? this.text.OpenServicesFile : this.text.CreateServicesFile;
  }

  // True when the list would be saved different from the one last read or saved.
  get hasChanges(): boolean {
    return this._editState === 'editing' && ServicesViewModel.toJson(this._rules) !== this._savedRulesJson;
  }

  // Whether the window may close without asking; otherwise the view blocks the title bar's close button.
  get canClose(): boolean {
    return !this.hasChanges || this._isDiscardConfirmed;
  }

  // True when the list would be saved different from the default one, or the file is unreadable.
  get canRestoreDefaults(): boolean {
    return (
      this._editState === 'unreadable' ||
      (this._editState === 'editing' && ServicesViewModel.toJson(this._rules) !== defaultRulesJson)
    );
  }

  // Reads the rules and adds a blank row, as the window is mostly opened to add a provider; a blank row is no change.
  // A broken file is reported and kept, to be fixed via openFileCommand or replaced via restoreDefaultsCommand.
  async load(): Promise<void> {
    // Checked apart from reading: a broken file still exists and is fixed by opening it.
    this._fileExists = await this.api.serviceRulesFileExists();
    this.onPropertyChanged('openFileText');

    try {
      const rows = this.toRows(await this.api.getServiceRules());
      // Set before reporting, as the binder then asks at once whether saving is possible.
      this._editState = 'editing';
      this._savedRulesJson = ServicesViewModel.toJson(rows);
      this.setRules([...rows, this.createRow()]);
    } catch (error) {
      this._editState = 'unreadable';
      this.onPropertyChanged('canRestoreDefaults');
      await this.showError(this.text.ServicesReadFailed, error);
    }
  }

  private addRule(): void {
    this.setRules([...this._rules, this.createRow()]);
  }

  private removeRule(rule: unknown): void {
    this.setRules(this._rules.filter(item => item !== rule));
  }

  // The first matching rule wins, so the user sets the order.
  private moveRule(rule: unknown, offset: number): void {
    const index = this.findMovableIndex(rule, offset);

    if (index === -1) {
      return;
    }

    const rules = [...this._rules];
    [rules[index], rules[index + offset]] = [rules[index + offset], rules[index]];
    this.setRules(rules);
  }

  private canMoveRule(rule: unknown, offset: number): boolean {
    return this.findMovableIndex(rule, offset) !== -1;
  }

  // The rule's index, or -1 if it is not in the list or the offset would move it past an end.
  private findMovableIndex(rule: unknown, offset: number): number {
    const index = this._rules.findIndex(item => item === rule);

    return index !== -1 && index + offset >= 0 && index + offset < this._rules.length ? index : -1;
  }

  // Changes only the window's list; the file keeps the old rules until saved.
  private restoreDefaults(): void {
    this._editState = 'editing';
    this.setRules(this.toRows(ServiceRecognitionService.DefaultRules));
  }

  // Blank rows are dropped; every other row needs a name and a key, or nothing is saved and the window stays.
  private async save(): Promise<void> {
    const rules = ServicesViewModel.toRules(this._rules);

    if (rules.some(rule => rule.name === '' || rule.keys.length === 0)) {
      await this.api.showMessage('warning', this.text.ServicesTitle, this.text.ServicesIncomplete);
      return;
    }

    try {
      await this.api.saveServiceRules(rules);
      // Compared with the saved list from now on, so the window closes without asking.
      this._savedRulesJson = ServicesViewModel.toJson(this._rules);
      this.onPropertyChanged('hasChanges');
      this.api.closeWindow();
    } catch (error) {
      await this.showError(this.text.ServicesSaveFailed, error);
    }
  }

  // The window closes: saving after the file is edited outside would undo those edits.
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

  // True when there are no unsaved changes or the user agrees to lose them.
  // Verb buttons answer the question: "Cancel" would mean the opposite of the window's own Cancel.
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

  // Blank without arguments, ready for a new service.
  private createRow(name = '', keys = ''): ServiceRuleRow {
    return new ServiceRuleRow(name, keys, () => this.onRulesEdited());
  }

  private toRows(rules: readonly ServiceRule[]): ServiceRuleRow[] {
    return rules.map(rule => this.createRow(rule.name, rule.keys.join(keySeparator + ' ')));
  }

  private async showError(text: string, error: unknown): Promise<void> {
    const reason = error instanceof Error ? error.message : String(error);
    await this.api.showMessage('error', this.text.ServicesTitle, UiTextService.format(text, reason));
  }

  // The rules as they would be saved: names trimmed, keys split, blank rows dropped.
  private static toRules(rows: readonly ServiceRuleRow[]): ServiceRule[] {
    return rows
      .map(row => ({ name: row.name.trim(), keys: ServicesViewModel.splitKeys(row.keys) }))
      .filter(rule => rule.name !== '' || rule.keys.length > 0);
  }

  // Lists are compared as saved, so separator spacing and blank rows are no change. Rules are built
  // as { name, keys }, like the defaults, so equal JSON means equal rules.
  private static toJson(rows: readonly ServiceRuleRow[]): string {
    return JSON.stringify(ServicesViewModel.toRules(rows));
  }

  private static splitKeys(keys: string): string[] {
    return keys
      .split(keySeparator)
      .map(key => key.trim())
      .filter(key => key !== '');
  }
}
