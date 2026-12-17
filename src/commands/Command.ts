// What a view element or a menu item runs. The binder queries canExecute again after every property change
// of the view model, so a command needs no event of its own to tell that it changed.
export interface Command {
  canExecute(parameter?: unknown): boolean;
  execute(parameter?: unknown): Promise<void> | void;
}
