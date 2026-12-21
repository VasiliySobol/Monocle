import type { Command } from './Command';

export class OpenFileCommand implements Command {
  constructor(private readonly action: () => Promise<void>) {}

  canExecute(): boolean {
    return true;
  }

  execute(): Promise<void> {
    return this.action();
  }
}
