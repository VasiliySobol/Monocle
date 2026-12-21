// @vitest-environment happy-dom
import { beforeEach, describe, expect, it } from 'vitest';
import type { Command } from '../../src/commands/Command';
import { UiLanguage } from '../../src/models/UiLanguage';
import { UiTextService, type UiTexts } from '../../src/services/UiTextService';
import { ObservableObject } from '../../src/viewmodels/ObservableObject';
import { Binder } from '../../src/views/Binder';

// A view model with one member of each kind the binder handles.
class TestViewModel extends ObservableObject {
  private _language: UiLanguage = UiLanguage.Ukrainian;
  private _name = 'ab';
  private _isChecked = false;
  private _items: Array<{ title: string }> = [];
  private _canRun = true;
  readonly executedWith: unknown[] = [];

  readonly runCommand: Command = {
    canExecute: () => this._canRun,
    execute: parameter => {
      this.executedWith.push(parameter);
    }
  };

  // Runs for any item but the first, the way moving an item up does.
  readonly itemCommand: Command = {
    canExecute: parameter => parameter !== this._items[0],
    execute: parameter => {
      this.executedWith.push(parameter);
    }
  };

  get text(): UiTexts {
    return UiTextService.for(this._language);
  }

  get name(): string {
    return this._name;
  }

  // Drops digits, the way a view model corrects what was typed.
  set name(value: string) {
    this._name = value.replace(/\d/g, '');
    this.onPropertyChanged('name');
  }

  get isChecked(): boolean {
    return this._isChecked;
  }

  set isChecked(value: boolean) {
    this._isChecked = value;
    this.onPropertyChanged('isChecked');
  }

  get items(): Array<{ title: string }> {
    return this._items;
  }

  get canRun(): boolean {
    return this._canRun;
  }

  setItems(items: Array<{ title: string }>): void {
    this._items = items;
    this.onPropertyChanged('items');
  }

  setLanguage(language: UiLanguage): void {
    this._language = language;
    this.onPropertyChanged('text');
  }

  setCanRun(canRun: boolean): void {
    this._canRun = canRun;
    this.onPropertyChanged('canRun');
  }
}

describe('Binder', () => {
  let viewModel: TestViewModel;

  beforeEach(() => {
    viewModel = new TestViewModel();
  });

  function bindPage(html: string): void {
    document.body.innerHTML = html;
    Binder.bind(document.body, viewModel);
  }

  function getElement<T extends HTMLElement>(selector: string): T {
    return document.querySelector<T>(selector)!;
  }

  function type(input: HTMLInputElement, value: string, caret: number): void {
    input.focus();
    input.value = value;
    input.setSelectionRange(caret, caret);
    input.dispatchEvent(new Event('input'));
  }

  it('bind_TextKey_ShowsTextOfCurrentLanguage', () => {
    // Arrange
    bindPage('<span data-text="Browse"></span>');

    // Act
    viewModel.setLanguage(UiLanguage.English);

    // Assert
    expect(getElement('span').textContent).toBe('Browse...');
  });

  it('bind_UnknownTextKey_ShowsKey', () => {
    // Act
    bindPage('<span data-text="NoSuchKey"></span>');

    // Assert
    expect(getElement('span').textContent).toBe('NoSuchKey');
  });

  it('bind_TextBox_UpdatesBothWays', () => {
    // Arrange
    bindPage('<input data-bind="name" />');
    const input = getElement<HTMLInputElement>('input');

    // Act
    type(input, 'abc', 3);

    // Assert
    expect(viewModel.name).toBe('abc');
    expect(input.value).toBe('abc');
  });

  it('bind_TextBoxCorrectedByViewModel_KeepsCaretAfterTypedText', () => {
    // Arrange
    bindPage('<input data-bind="name" />');
    const input = getElement<HTMLInputElement>('input');

    // Act
    type(input, 'a1b', 2);

    // Assert
    expect(input.value).toBe('ab');
    expect(input.selectionStart).toBe(1);
  });

  it('bind_CheckBox_UpdatesBothWays', () => {
    // Arrange
    bindPage('<input type="checkbox" data-bind="isChecked" />');
    const checkBox = getElement<HTMLInputElement>('input');

    // Act
    checkBox.click();

    // Assert
    expect(viewModel.isChecked).toBe(true);
    viewModel.isChecked = false;
    expect(checkBox.checked).toBe(false);
  });

  it('bind_OtherElement_ShowsPropertyAsText', () => {
    // Arrange
    bindPage('<span data-bind="name"></span>');

    // Act
    viewModel.name = 'xyz';

    // Assert
    expect(getElement('span').textContent).toBe('xyz');
  });

  it('bind_Items_ShowsTemplateForEachItem', () => {
    // Arrange
    bindPage(
      '<ul data-items="items" data-template="row"></ul>' +
        '<template id="row"><li><i data-text="RowNewName"></i><b data-item-text="title" data-item-title="title"></b></li></template>'
    );

    // Act
    viewModel.setItems([{ title: 'Газ.pdf' }, { title: 'Вода.pdf' }]);

    // Assert
    const rows = [...document.querySelectorAll('li')];
    expect(rows.map(row => row.querySelector('b')?.textContent)).toEqual(['Газ.pdf', 'Вода.pdf']);
    expect(rows.map(row => row.querySelector('b')?.title)).toEqual(['Газ.pdf', 'Вода.pdf']);
    expect(rows[0].querySelector('i')?.textContent).toBe('Нова назва');
  });

  it('bind_ItemTextBox_ShowsFieldAndWritesTypedTextIntoItem', () => {
    // Arrange
    bindPage(
      '<ul data-items="items" data-template="row"></ul>' +
        '<template id="row"><li><input data-item-bind="title" /></li></template>'
    );
    viewModel.setItems([{ title: 'Газ' }]);
    const input = getElement<HTMLInputElement>('input');

    // Act
    const shownValue = input.value;
    type(input, 'Вода', 4);

    // Assert
    expect(shownValue).toBe('Газ');
    expect(viewModel.items[0].title).toBe('Вода');
    // The list is not shown again, so the text box keeps the focus
    expect(document.activeElement).toBe(input);
  });

  it('bind_ItemCommand_RunsWithItsItem', () => {
    // Arrange
    bindPage(
      '<ul data-items="items" data-template="row"></ul>' +
        '<template id="row"><li><button data-item-command="itemCommand"></button></li></template>'
    );
    viewModel.setItems([{ title: 'Газ' }, { title: 'Вода' }]);

    // Act
    document.querySelectorAll('button')[1].click();

    // Assert
    expect(viewModel.executedWith).toEqual([viewModel.items[1]]);
  });

  it('bind_ItemCommand_DisablesButtonOfItemItCannotRunFor', () => {
    // Arrange
    bindPage(
      '<ul data-items="items" data-template="row"></ul>' +
        '<template id="row"><li><button data-item-command="itemCommand"></button></li></template>'
    );

    // Act
    viewModel.setItems([{ title: 'Газ' }, { title: 'Вода' }]);

    // Assert
    const buttons = [...document.querySelectorAll('button')];
    expect(buttons.map(button => button.disabled)).toEqual([true, false]);
  });

  it('bind_ItemsWithoutTemplate_Throws', () => {
    // Act
    const act = () => bindPage('<ul data-items="items" data-template="missing"></ul>');

    // Assert
    expect(act).toThrow('missing');
  });

  it('bind_Command_RunsOnClickWithParameter', () => {
    // Arrange
    bindPage('<button data-command="runCommand" data-command-parameter="uk"></button>');

    // Act
    getElement('button').click();

    // Assert
    expect(viewModel.executedWith).toEqual(['uk']);
  });

  it('bind_Command_DisablesButtonWhileItCannotExecute', () => {
    // Arrange
    bindPage('<button data-command="runCommand"></button>');
    const button = getElement<HTMLButtonElement>('button');

    // Act
    viewModel.setCanRun(false);

    // Assert
    expect(button.disabled).toBe(true);
    viewModel.setCanRun(true);
    expect(button.disabled).toBe(false);
  });

  it('execute_CommandCannotExecute_DoesNotRunIt', () => {
    // Arrange
    viewModel.setCanRun(false);

    // Act
    Binder.execute(viewModel, 'runCommand', 'en');

    // Assert
    expect(viewModel.executedWith).toEqual([]);
  });

  it('execute_UnknownCommand_DoesNothing', () => {
    // Act
    const act = () => Binder.execute(viewModel, 'noSuchCommand');

    // Assert
    expect(act).not.toThrow();
  });
});
