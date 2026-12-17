import type { Command } from './Command';

export class DropCommand implements Command {
  constructor(private readonly action: (path: string) => Promise<void>) {}

  canExecute(): boolean {
    return true;
  }

  async execute(parameter?: unknown): Promise<void> {
    if (typeof parameter === 'string') {
      await this.action(parameter);
    }
  }
}
