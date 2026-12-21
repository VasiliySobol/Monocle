import type { Command } from './Command';

// The parameter is the list item whose button was clicked; the view model looks it up in its list.
export class MoveCommand implements Command {
  constructor(
    private readonly action: (item: unknown) => void,
    private readonly condition: (item: unknown) => boolean
  ) {}

  canExecute(parameter?: unknown): boolean {
    return this.condition(parameter);
  }

  execute(parameter?: unknown): void {
    this.action(parameter);
  }
}
