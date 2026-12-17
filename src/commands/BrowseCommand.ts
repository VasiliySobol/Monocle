import type { Command } from './Command';

export class BrowseCommand implements Command {
  constructor(private readonly action: () => Promise<void>) {}

  canExecute(): boolean {
    return true;
  }

  execute(): Promise<void> {
    return this.action();
  }
}
