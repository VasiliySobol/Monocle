import type { Command } from '../commands/Command';
import type { UiTextKey, UiTexts } from '../services/UiTextService';
import type { ObservableObject } from '../viewmodels/ObservableObject';

// What the binder needs from a view model; any other property or command is looked up by name.
export type BindableViewModel = ObservableObject & { readonly text: UiTexts };

// Keeps elements showing a view model property: update runs again when one of the properties changes.
interface Binding {
  properties: readonly string[];
  update(): void;
}

// Connects a page to its view model through data-* attributes, so the markup itself says what each element shows or runs:
//   data-text="Key"            shows the UI text text[Key]
//   data-bind="property"       two-way for a text box or check box, one-way text for any other element
//   data-command="command"     runs the command on click, with data-command-parameter if given,
//                              and disables the element while the command cannot execute
//   data-items="property"      shows each item of the property with the <template> whose id is in data-template;
//                              inside the template data-item-text and data-item-title show an item field,
//                              data-item-bind edits one in a text box, and data-item-command runs a command
//                              with the item as its parameter
export class Binder {
  // Fills the page from the view model and keeps it updated on every property change.
  static bind(root: Document | HTMLElement, viewModel: BindableViewModel): void {
    const bindings = [
      ...Binder.bindTexts(root, viewModel),
      ...Binder.bindProperties(root, viewModel),
      ...Binder.bindItems(root, viewModel)
    ];
    const commandElements = Binder.bindCommands(root, viewModel);

    for (const binding of bindings) {
      binding.update();
    }

    Binder.updateCommandStates(commandElements, viewModel);

    viewModel.addPropertyChangedListener(propertyName => {
      for (const binding of bindings) {
        if (binding.properties.includes(propertyName)) {
          binding.update();
        }
      }

      // Any change may let a command run or stop it, so all of them are asked again.
      Binder.updateCommandStates(commandElements, viewModel);
    });
  }

  // Runs the named command of the view model if it can execute; menu items of the main process use it too.
  static execute(viewModel: BindableViewModel, commandName: string, parameter?: unknown): void {
    const command = Binder.getCommand(viewModel, commandName);

    if (command?.canExecute(parameter)) {
      void command.execute(parameter);
    }
  }

  // Binds the elements that show a UI text.
  private static bindTexts(root: Document | HTMLElement, viewModel: BindableViewModel): Binding[] {
    return Binder.query(root, '[data-text]').map(element => ({
      properties: ['text'],
      update: () => Binder.showText(element, viewModel)
    }));
  }

  // Binds text boxes and check boxes both ways, and any other element one way, to a view model property.
  private static bindProperties(root: Document | HTMLElement, viewModel: BindableViewModel): Binding[] {
    return Binder.query(root, '[data-bind]').map(element => {
      const property = element.dataset.bind ?? '';

      if (element instanceof HTMLInputElement && element.type === 'checkbox') {
        element.addEventListener('change', () => Reflect.set(viewModel, property, element.checked));

        return {
          properties: [property],
          update: () => {
            element.checked = Boolean(Reflect.get(viewModel, property));
          }
        };
      }

      if (element instanceof HTMLInputElement) {
        element.addEventListener('input', () => Reflect.set(viewModel, property, element.value));

        return {
          properties: [property],
          update: () => Binder.showValue(element, String(Reflect.get(viewModel, property)))
        };
      }

      return {
        properties: [property],
        update: () => {
          element.textContent = String(Reflect.get(viewModel, property));
        }
      };
    });
  }

  // Binds the lists, which show their items through a template.
  private static bindItems(root: Document | HTMLElement, viewModel: BindableViewModel): Binding[] {
    return Binder.query(root, '[data-items]').map(list => {
      const property = list.dataset.items ?? '';
      const template = list.ownerDocument.getElementById(list.dataset.template ?? '');

      if (!(template instanceof HTMLTemplateElement)) {
        throw new Error(`No <template id="${list.dataset.template}"> for the items of "${property}".`);
      }

      return {
        // The items show UI texts too, so they are rebuilt when the language changes.
        properties: [property, 'text'],
        update: () => {
          const items = Reflect.get(viewModel, property);
          const elements = Array.isArray(items) ? items.map(item => Binder.createItem(template, item, viewModel)) : [];
          list.replaceChildren(...elements);
        }
      };
    });
  }

  // Makes the elements run their command on click; returns them to keep their enabled state current.
  private static bindCommands(root: Document | HTMLElement, viewModel: BindableViewModel): HTMLElement[] {
    const elements = Binder.query(root, '[data-command]');

    for (const element of elements) {
      element.addEventListener('click', event => {
        // A link would otherwise also navigate to its address.
        event.preventDefault();
        Binder.execute(viewModel, element.dataset.command ?? '', element.dataset.commandParameter);
      });
    }

    return elements;
  }

  // Disables the elements whose command cannot execute now.
  private static updateCommandStates(elements: readonly HTMLElement[], viewModel: BindableViewModel): void {
    for (const element of elements) {
      if (element instanceof HTMLButtonElement) {
        const command = Binder.getCommand(viewModel, element.dataset.command ?? '');
        element.disabled = !(command?.canExecute(element.dataset.commandParameter) ?? false);
      }
    }
  }

  // Builds the elements of one item from the template.
  private static createItem(template: HTMLTemplateElement, item: unknown, viewModel: BindableViewModel): DocumentFragment {
    const fragment = template.content.cloneNode(true) as DocumentFragment;

    for (const element of Binder.query(fragment, '[data-text]')) {
      Binder.showText(element, viewModel);
    }

    for (const element of Binder.query(fragment, '[data-item-text]')) {
      element.textContent = Binder.getItemField(item, element.dataset.itemText);
    }

    for (const element of Binder.query(fragment, '[data-item-title]')) {
      element.title = Binder.getItemField(item, element.dataset.itemTitle);
    }

    for (const element of Binder.query(fragment, '[data-item-bind]')) {
      Binder.bindItemTextBox(element, item);
    }

    for (const element of Binder.query(fragment, '[data-item-command]')) {
      Binder.bindItemCommand(element, item, viewModel);
    }

    return fragment;
  }

  // Shows an item field in a text box and writes what is typed back into the item. The list is not shown again,
  // which would take the focus away at each key; an item whose changes matter reports them from its setter.
  private static bindItemTextBox(element: HTMLElement, item: unknown): void {
    const field = element.dataset.itemBind ?? '';

    if (!(element instanceof HTMLInputElement) || typeof item !== 'object' || item === null) {
      return;
    }

    element.value = Binder.getItemField(item, field);
    element.addEventListener('input', () => Reflect.set(item, field, element.value));
  }

  // Runs the command with the item on click. Whether the button is enabled is decided when the item is shown;
  // the list is shown again whenever it changes, and with it what can be done to each item.
  private static bindItemCommand(element: HTMLElement, item: unknown, viewModel: BindableViewModel): void {
    const commandName = element.dataset.itemCommand ?? '';

    element.addEventListener('click', event => {
      event.preventDefault();
      Binder.execute(viewModel, commandName, item);
    });

    if (element instanceof HTMLButtonElement) {
      element.disabled = !(Binder.getCommand(viewModel, commandName)?.canExecute(item) ?? false);
    }
  }

  // Shows the UI text the element names; a key missing from the texts shows as is, to stand out.
  private static showText(element: HTMLElement, viewModel: BindableViewModel): void {
    const key = element.dataset.text ?? '';
    element.textContent = viewModel.text[key as UiTextKey] ?? key;
  }

  // Writes the value into the text box, keeping the caret in place when the view model changed what was typed.
  private static showValue(input: HTMLInputElement, value: string): void {
    if (input.value === value) {
      return;
    }

    const caret = Math.max(0, (input.selectionEnd ?? input.value.length) - (input.value.length - value.length));
    input.value = value;

    if (input === input.ownerDocument.activeElement) {
      input.setSelectionRange(caret, caret);
    }
  }

  private static getItemField(item: unknown, field: string | undefined): string {
    const value: unknown = typeof item === 'object' && item !== null ? Reflect.get(item, field ?? '') : undefined;

    return value === undefined || value === null ? '' : String(value);
  }

  private static getCommand(viewModel: BindableViewModel, name: string): Command | undefined {
    const command: unknown = Reflect.get(viewModel, name);

    return typeof command === 'object' && command !== null && 'execute' in command && 'canExecute' in command
      ? (command as Command)
      : undefined;
  }

  private static query(root: ParentNode, selector: string): HTMLElement[] {
    return [...root.querySelectorAll<HTMLElement>(selector)];
  }
}
