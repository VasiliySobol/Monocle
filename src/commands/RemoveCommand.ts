import type { Command } from './Command';

// The parameter is the clicked button's list item; the view model looks it up.
export class RemoveCommand implements Command {
  constructor(private readonly action: (item: unknown) => void) {}

  canExecute(): boolean {
    return true;
  }

  execute(parameter?: unknown): void {
    this.action(parameter);
  }
}
