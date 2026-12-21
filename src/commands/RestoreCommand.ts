import type { Command } from './Command';

export class RestoreCommand implements Command {
  constructor(
    private readonly action: () => void,
    private readonly condition: () => boolean
  ) {}

  canExecute(): boolean {
    return this.condition();
  }

  execute(): void {
    this.action();
  }
}
