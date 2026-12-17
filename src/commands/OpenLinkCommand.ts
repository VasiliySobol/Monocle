import type { Command } from './Command';

export class OpenLinkCommand implements Command {
  constructor(private readonly action: (url: string) => Promise<void>) {}

  canExecute(): boolean {
    return true;
  }

  async execute(parameter?: unknown): Promise<void> {
    if (typeof parameter === 'string') {
      await this.action(parameter);
    }
  }
}
