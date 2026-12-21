import type { Command } from './Command';

// The action may ask first, as the Services window does about unsaved changes.
export class CloseCommand implements Command {
  constructor(private readonly action: () => Promise<void> | void) {}

  canExecute(): boolean {
    return true;
  }

  execute(): Promise<void> | void {
    return this.action();
  }
}
