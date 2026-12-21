import type { Command } from './Command';

// The parameter is the list item whose button was clicked; the view model looks it up in its list.
export class RemoveCommand implements Command {
  constructor(private readonly action: (item: unknown) => void) {}

  canExecute(): boolean {
    return true;
  }

  execute(parameter?: unknown): void {
    this.action(parameter);
  }
}
