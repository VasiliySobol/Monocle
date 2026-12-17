import type { Command } from './Command';

export class CloseCommand implements Command {
  constructor(private readonly action: () => void) {}

  canExecute(): boolean {
    return true;
  }

  execute(): void {
    this.action();
  }
}
