import type { Command } from './Command';

export class RenameCommand implements Command {
  constructor(
    private readonly action: () => Promise<void>,
    private readonly condition: () => boolean
  ) {}

  canExecute(): boolean {
    return this.condition();
  }

  execute(): Promise<void> {
    return this.action();
  }
}
